# The CODESYS gateway protocol, as observed

Notes on the wire protocol this simulator speaks to reach a CODESYS / EcoStruxure Machine Expert soft-PLC. Implementation lives in [`src/MeSimGatewayEngine.vb`](../src/MeSimGatewayEngine.vb).

> **This is not official documentation.** It is a description of what one working client sends and what the gateway accepts, established by observation against Machine Expert running in simulation mode. Several fields below are constants that were found to work and whose meaning is unknown. They are marked as such rather than guessed at. Other CODESYS versions may differ.

**Endpoint:** TCP `127.0.0.1:1217`, node name `MachineExpert_Simulation`.

---

## Framing

Every message is an envelope. Requests and responses share the same 16-byte header.

```
offset  size  field
     0     4  magic          6B 6A 77 B6
     4     4  message class  four tag bytes, see below
     8     4  sequence       little-endian uint32, incremented per request
    12     4  payload length little-endian int32
    16     n  payload
```

The gateway **echoes the sequence number** in the response header at the same offset. That echo is the only thing tying a reply to its request, and it matters more than it looks — see [Desynchronisation](#desynchronisation).

Message classes seen:

| Tags | Meaning |
|---|---|
| `01 00 01 00` | Capability exchange |
| `01 00 02 00` | Channel open |
| `01 01 02 00` | Node select |
| `03 00 01 00` | Channel create |
| `03 00 03 00` | Channel service — carries an inner block |

## The inner block

Everything after channel creation travels inside a second envelope, carried in the payload of a `03 00 03 00` message.

```
offset  size  field
     0     1  channel id      returned by channel create
     4     4  inner length    total - 8
     8     4  marker          55 CD 10 00   (purpose unknown, constant)
    12     1  service group
    14     1  service
    16     4  session id      zero until login returns one
    20     4  payload length
    28     n  payload
```

Services used:

| Group | Service | Operation |
|---:|---:|---|
| 1 | 1 | Get info |
| 1 | 2 | Login |
| 9 | 7 | Get application info |
| 9 | 1 | Subscribe to a variable list |
| 9 | 3 | Read subscribed values |
| 9 | 4 | Write one variable |

---

## Session establishment

Order matters; each step depends on state established by the previous one.

**1 — Capability.** Class `01 00 01 00`, 4-byte payload, first byte `02`.

**2 — Channel open.** Class `01 00 02 00`, no payload.

**3 — Node select.** Class `01 01 02 00`. Payload is 8 zero bytes followed by the node name as **UTF-16LE**, NUL-terminated. Note the encoding — the node name is UTF-16 here, while variable names later are ASCII. Mixing the two is an easy way to waste an afternoon.

**4 — Channel create.** Class `03 00 01 00`, 82-byte payload, mostly zero. Non-zero fields: `[4]=2`, `[8]=64`, `[9]=1`, and `[36..37] = 0x07D0` (2000, plausibly a timeout in milliseconds). **The response's first byte is the channel id**, needed by every inner block from here on.

**5 — Get info.** Inner service 1/1 with a zero session id.

**6 — Login.** Inner service 1/2, zero session, carrying a fixed 60-byte credential blob. **The last four bytes of the response are the session id**, and everything afterwards must carry it.

**7 — Get application info.** Inner service 9/7 with the session id. From the response: bytes 60–63 are an **application pointer**, bytes 64–67 an **application cookie**. Both are needed to subscribe.

**8 — Subscribe.** Inner service 9/1. Payload is a 24-byte header followed by one entry per variable.

```
header
     0     3  19 84 80        (constant, purpose unknown)
     4     1  72
     6     1  1
     8     4  application pointer
    12     4  application cookie
    16     3  24 84 80        (constant, purpose unknown)
    20     4  variable count

each entry
     0     1  25
     1     1  26
     2     1  type: 22 = INT, 23 = BOOL
     4     n  full variable name, ASCII, NUL-terminated,
              zero-padded to a 4-byte boundary
```

Variable names are fully qualified: `Application.GVL.TT_101`. They are matched **exactly** by the gateway — a case difference or a missing underscore is not a warning, it is a failed write with a non-zero result code.

From the response: bytes 20–23 are a **subscription handle**, bytes 24–27 a **subscription cookie**.

---

## Reading

Inner service 9/3, payload is handle followed by cookie (8 bytes). The response carries a fixed 32-byte preamble, then **one 12-byte record per subscribed variable**, in subscription order, with the value as a little-endian int32 at offset +8 within each record.

Polling runs at roughly 200 ms.

## Writing

Inner service 9/4. Payload is a small header, the fully qualified variable name padded to 4 bytes, then a value block whose type byte is `1` for BOOL and `2` for INT, followed by the little-endian int32 value.

**The result code is at offset 16 of the response**, and zero means success. Anything else is a failed write — most often a name that does not exactly match a variable in the global variable list.

---

## Desynchronisation

This is the part worth reading if you are implementing your own client.

Because request and response are matched only by an echoed sequence number, a client that assumes "next frame off the socket is my reply" will work perfectly until the first time it isn't — and then it will be permanently one cycle behind, reporting stale values forever, without ever raising an error.

Two defences are implemented, and both were clearly earned rather than designed:

**Length sanity check.** A response declaring a payload length that is negative or above 65536 means the stream is no longer aligned to a frame boundary. Reading that length would consume arbitrary bytes and make things worse. The cycle is abandoned instead:

```
Read desync: implausible dataLen=… — skipping cycle
```

**Stale frame draining.** When a frame arrives whose echoed sequence is not the one being awaited, it is read fully — so the stream stays frame-aligned — then discarded, and the read is retried up to eight times:

```
Drained stale frame seq=0x… (waiting for 0x…)
```

Reading the frame *fully* before discarding it is the subtle part. Dropping the header alone would leave the payload in the buffer and guarantee the desynchronisation it was meant to fix.

Writes are serialised under a lock, since a write and a poll sharing one socket is exactly how the sequence numbers get interleaved in the first place.

---

## Why not OPC UA or Modbus

Both would have been easier. Neither is free:

- **OPC UA** means configuring a server in the PLC project — a step that can silently fail, and one more thing for a beginner to get wrong before they have written any logic.
- **Modbus** means mapping every tag to a register number by hand, and maintaining that mapping in two places.

Talking to the gateway directly means the student adds a variable to the global variable list and it is simply *there*, by name. For a teaching tool, keeping the setup path short is worth the cost of implementing a protocol.
