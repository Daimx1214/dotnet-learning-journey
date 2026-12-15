# OAuth Authorization Code Flow with PKCE

Mobile and single-page apps are **public clients**: anything shipped in the
binary can be extracted, so they cannot keep a client secret. The OAuth 2.0
authorization code flow alone is unsafe for them — an intercepted code
could be redeemed by someone else. PKCE (Proof Key for Code Exchange,
RFC 7636, pronounced "pixy") closes that hole, and current best practice
(RFC 9700) recommends it for all clients, confidential ones included.

## The Two Values

Before redirecting the user to the authorization server, the client creates:

- **`code_verifier`** — a high-entropy random string, 43–128 characters
  from the unreserved set `[A-Z a-z 0-9 - . _ ~]`. It stays on the client.
- **`code_challenge`** — derived from the verifier. With the `S256` method:
  `BASE64URL-ENCODE(SHA256(ASCII(code_verifier)))`, no padding.

The challenge goes in the authorization request; the verifier is only sent
later, directly to the token endpoint. An attacker who intercepts the
authorization code does not know the verifier and cannot redeem the code.

## The Flow

```text
1. Client -> Authorization endpoint:
   GET /authorize?response_type=code&client_id=app
       &redirect_uri=myapp://callback&scope=openid profile
       &state=xyz&code_challenge=E9Melhoa2...&code_challenge_method=S256
2. User signs in and consents; server redirects back with ?code=...&state=xyz
3. Client -> Token endpoint (back channel):
   POST /token  grant_type=authorization_code&code=...
                &redirect_uri=myapp://callback&client_id=app
                &code_verifier=dBjftJeZ4CVP-...
4. Server hashes the verifier, compares with the stored challenge,
   and only then issues access/ID tokens.
```

## Worked Example (RFC 7636, Verified)

The RFC's own test vector:

```text
code_verifier  = dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk   (43 chars)
SHA256(verifier), base64url-encoded without padding:
code_challenge = E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM   (43 chars)
```

Both values were recomputed independently (Python `hashlib.sha256` +
base64url) and match the RFC exactly. In C# the derivation is:

```csharp
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;   // Base64UrlTextEncoder

string verifier = Base64UrlTextEncoder.Encode(RandomNumberGenerator.GetBytes(32));
string challenge = Base64UrlTextEncoder.Encode(
    SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
```

32 random bytes encode to exactly 43 base64url characters — the minimum
verifier length — with 256 bits of entropy.

## state vs PKCE: Different Jobs

- **`state`** protects the *client* against CSRF: it binds the redirect
  response to the request the client actually started. Generate it randomly,
  verify it on return.
- **PKCE** protects the *authorization code* against interception and
  injection: it binds redemption of the code to whoever started the flow.

You need both; neither replaces the other. (With OpenID Connect, `nonce`
additionally binds the ID token to the authentication request.)

## Pitfalls

- **Using `plain` challenge method** (challenge = verifier). It exists for
  constrained legacy clients; `S256` is supported everywhere modern — use it.
- **Reusing a verifier** across flows, or generating it with a weak RNG.
  Fresh `RandomNumberGenerator` bytes per authorization request.
- **Skipping `state` verification** because "PKCE covers it" — it does not.
- **Implicit flow for SPAs.** Tokens in URL fragments are deprecated;
  authorization code + PKCE is the replacement.

## Key Takeaways

- PKCE lets public clients use the authorization code flow safely: send
  `S256` challenge up front, reveal the verifier only at the token endpoint.
- Verifier: 43–128 chars, fresh random per flow; challenge is its SHA-256,
  base64url-encoded.
- Keep `state` for CSRF — PKCE and `state` solve different problems.
