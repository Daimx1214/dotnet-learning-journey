# Authenticated Encryption with AES-GCM in .NET

AES in CBC mode encrypts but does not authenticate: an attacker can flip
bits in the ciphertext and decryption will happily produce corrupted
plaintext. AES-GCM is an AEAD mode — it encrypts and produces an
authentication tag, so any tampering is detected on decryption. In .NET it
lives in `System.Security.Cryptography.AesGcm`.

## The Three Inputs You Must Manage

- **Key**: 128, 192, or 256 bits (16, 24, or 32 bytes). Prefer 256.
- **Nonce**: 12 bytes (96 bits) is the standard size. It must be unique for
  every encryption under the same key — reuse is catastrophic (see below).
- **Tag**: 16 bytes (128 bits) of authentication data produced by encryption
  and verified by decryption. Never truncate it.

Optionally you can pass **associated data**: bytes that are authenticated
but not encrypted, e.g. a record ID, so ciphertext cannot be transplanted
into a different row undetected.

## Encrypt and Decrypt

```csharp
using System.Security.Cryptography;

byte[] key = RandomNumberGenerator.GetBytes(32);       // 256-bit key
byte[] nonce = RandomNumberGenerator.GetBytes(12);     // fresh per message
byte[] plaintext = "attack at dawn"u8.ToArray();
byte[] associated = "record-42"u8.ToArray();

byte[] ciphertext = new byte[plaintext.Length];        // same length as input
byte[] tag = new byte[16];

using var aes = new AesGcm(key, tagSizeInBytes: 16);
aes.Encrypt(nonce, plaintext, ciphertext, tag, associated);

// Store/transmit nonce + tag + ciphertext together; none of them is secret.
byte[] recovered = new byte[ciphertext.Length];
aes.Decrypt(nonce, ciphertext, tag, recovered, associated);
Console.WriteLine(System.Text.Encoding.UTF8.GetString(recovered));
```

The `tagSizeInBytes` constructor argument was added in .NET 8; before that
the constructor took only the key and always used a 16-byte tag. GCM is a
stream-like mode, so ciphertext length equals plaintext length exactly —
no padding is involved.

## Worked Example: What Tampering Does

Flip one bit of the ciphertext (or the tag, nonce, or associated data) and
decryption refuses to return anything:

```csharp
ciphertext[0] ^= 0x01;
try
{
    aes.Decrypt(nonce, ciphertext, tag, recovered, associated);
}
catch (CryptographicException)
{
    Console.WriteLine("Tampering detected - no plaintext released.");
}
```

This is the whole point of AEAD: you never act on unauthenticated plaintext,
and there is no padding-oracle surface like CBC has.

## The Nonce Rule

Reusing a nonce with the same key breaks GCM completely: XORing two
ciphertexts cancels the keystream and reveals the XOR of the plaintexts,
and the authentication key can be recovered, allowing forgeries. With
random 96-bit nonces, birthday collisions become a concern after roughly
2^32 messages under one key, so for high-volume systems either rotate keys
well before that or use a counter-based nonce. For ordinary application
use, a fresh random 12-byte nonce per message plus sensible key rotation
is the standard approach.

## Pitfalls

- **Encrypting passwords with AES-GCM.** Reversible encryption is the wrong
  tool; use a password hash (PBKDF2/Argon2/bcrypt) instead.
- **Hard-coding the key** in source or config committed to git. Load it from
  a secret store / KMS and plan for rotation (store a key ID alongside).
- **Forgetting to store the nonce and tag** with the ciphertext — decryption
  is impossible without both.
- **Platform support:** `AesGcm` requires OS crypto support; check
  `AesGcm.IsSupported` on unusual platforms before relying on it.

## Key Takeaways

- AES-GCM gives confidentiality plus integrity: tampering throws
  `CryptographicException` instead of yielding corrupted plaintext.
- Use a 256-bit key, a fresh random 12-byte nonce per message, and the full
  16-byte tag; bind context with associated data.
- Nonce reuse under one key is the one unforgivable mistake — design so it
  cannot happen.
