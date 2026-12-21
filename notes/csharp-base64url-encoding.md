# Base64Url Encoding in C#: URL-Safe Base64 for JWTs and Tokens

Standard Base64 uses `+`, `/`, and `=` padding. All three are awkward in
URLs: `+` means space in a query string, `/` splits path segments, and `=`
needs escaping in some contexts. **Base64Url** (RFC 4648 §5) fixes this
with two character swaps and no padding:

```text
Standard Base64 alphabet tail:  ... 62 = '+', 63 = '/'
Base64Url alphabet tail:        ... 62 = '-', 63 = '_'
Padding '=' characters:         stripped entirely
```

JWTs are the most famous user: each of the three dot-separated segments
(header, payload, signature) is Base64Url-encoded, which is why a JWT can
travel in a URL or an `Authorization` header untouched.

## Worked example: bytes FB FF

Take the two bytes `0xFB 0xFF` = binary `11111011 11111111`. Split into
6-bit groups, padding the final group with zero bits:

```text
111110 111111 1111(00)
  62     63     60
  '+'    '/'    '8'
```

Standard Base64 gives `+/8=` (one `=` because 2 input bytes leave one
padding character). Base64Url swaps `+`→`-` and `/`→`_` and drops the
padding, giving:

```text
FB FF  ->  "-_8"
```

## Re-padding when decoding

Because padding is stripped, a decoder must restore it from the length.
Base64 encodes 3 bytes as 4 characters, so a valid unpadded length mod 4
can only be 0, 2, or 3 (length mod 4 = 1 is impossible and means corrupt
input):

```text
length % 4 == 0  ->  add nothing
length % 4 == 2  ->  add "=="
length % 4 == 3  ->  add "="
length % 4 == 1  ->  invalid input
```

Check with the example: `"-_8"` has length 3, so add one `=` → `"-_8="`,
swap back to `"+/8="`, decode to `FB FF`. Correct.

## .NET support

.NET 9 added a first-class API in `System.Buffers.Text`:

```csharp
using System.Buffers.Text;

byte[] data = { 0xFB, 0xFF };
string encoded = Base64Url.EncodeToString(data);   // "-_8"
byte[] decoded = Base64Url.DecodeFromChars(encoded); // FB FF
```

On older frameworks there is no built-in Base64Url, so the manual fallback
is a few lines on top of `Convert.ToBase64String`:

```csharp
static string ToBase64Url(byte[] data) =>
    Convert.ToBase64String(data)
           .TrimEnd('=')
           .Replace('+', '-')
           .Replace('/', '_');

static byte[] FromBase64Url(string s)
{
    s = s.Replace('-', '+').Replace('_', '/');
    s = (s.Length % 4) switch
    {
        2 => s + "==",
        3 => s + "=",
        0 => s,
        _ => throw new FormatException("Invalid Base64Url length.")
    };
    return Convert.FromBase64String(s);
}
```

Note that `Microsoft.IdentityModel.Tokens.Base64UrlEncoder` exists in the
JWT libraries if you already reference them, but the manual version above
has no dependency and is easy to unit-test.

## Where it shows up

- JWT header/payload/signature segments.
- OAuth 2.0 PKCE `code_challenge` (Base64Url of the SHA-256 hash).
- WebAuthn / passkey credential IDs and challenges.
- Any opaque token you put in a URL path or query string.

## Key Takeaways

- Base64Url = Base64 with `+`→`-`, `/`→`_`, and padding stripped.
- Example: bytes `FB FF` encode to `"-_8"` (standard would be `"+/8="`).
- Decoding re-pads by length mod 4: 2→`==`, 3→`=`, 0→nothing, 1→invalid.
- .NET 9 has `System.Buffers.Text.Base64Url`; older versions use the
  short manual fallback over `Convert.ToBase64String`.
