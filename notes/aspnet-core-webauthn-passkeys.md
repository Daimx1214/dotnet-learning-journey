# WebAuthn and Passkeys in ASP.NET Core

WebAuthn is the browser API that lets a website authenticate users with public-key cryptography instead of passwords. A passkey is a WebAuthn credential stored by the user's device or password manager and synced across their devices. Because the private key never leaves the authenticator and each credential is bound to one website's origin, passkeys are inherently resistant to phishing and credential stuffing.

## How Registration and Login Work

During registration, the server sends a random challenge. The authenticator creates a new key pair for that site, keeps the private key, and returns the public key plus an attestation. The server stores the public key against the user account. During login, the server sends a fresh challenge, the authenticator signs it with the private key after the user approves with biometrics or a PIN, and the server verifies the signature with the stored public key. No shared secret crosses the network, so a database leak does not give attackers anything they can replay.

## Implementing It in ASP.NET Core

ASP.NET Core does not ship a built-in WebAuthn server, so most projects use a library such as Fido2NetLib. The flow is two endpoints per ceremony: one that returns options (including the challenge) and one that verifies the browser's response. The challenge must be stored server-side (for example, in session or a short-lived cache entry) and checked on the response, otherwise replay attacks become possible.

```csharp
// Registration: create options for the browser
var user = new Fido2User
{
    Id = Encoding.UTF8.GetBytes(appUser.Id),
    Name = appUser.Email,
    DisplayName = appUser.DisplayName
};

var options = fido2.RequestNewCredential(new RequestNewCredentialParams
{
    User = user,
    ExcludeCredentials = existingCredentials, // avoid duplicate passkeys
    AuthenticatorSelection = new AuthenticatorSelection
    {
        ResidentKey = ResidentKeyRequirement.Preferred, // enables passkeys
        UserVerification = UserVerificationRequirement.Preferred
    },
    AttestationPreference = AttestationConveyancePreference.None
});

// Persist options.Challenge server-side, then return options as JSON
// for navigator.credentials.create() in the browser.
```

On the client, `navigator.credentials.create()` (registration) and `navigator.credentials.get()` (login) do the browser side; the results are posted back for verification with the library's `MakeNewCredentialAsync` and `MakeAssertionAsync` methods.

## Practical Considerations

A few details decide whether the feature feels smooth. Set the relying party ID to your domain — credentials created for `example.com` will not work on `login.example.com` unless the RP ID is the shared parent domain. Allow multiple credentials per user, because people have a phone, a laptop, and maybe a hardware key; store a friendly name and creation date for each so users can revoke a lost device. Keep a fallback (password or email link) during the transition, since not every user has a passkey-capable setup yet, and treat account recovery carefully — recovery is where strong authentication is most often undermined.

For scale: a stored credential is small — a credential ID, a public key (a few hundred bytes), a signature counter, and metadata — so even a million users with two passkeys each is well under a gigabyte of credential data.

Two settings deserve attention when you configure the ceremony. `UserVerification` controls whether the authenticator must verify the user (biometrics or PIN) or merely prove possession of the device; requiring it turns the passkey into a genuine two-factor login in a single gesture. `ResidentKey` (discoverable credentials) is what lets the browser offer "sign in with a passkey" without the user typing a username first, because the credential itself carries the user handle.

The signature counter returned with each login is a clone-detection aid: if a counter ever goes backwards, the private key may have been copied. In practice many platform passkeys always report a counter of zero because the key is synced, so treat a non-increasing counter as a signal to log rather than a hard failure.

Finally, test the full lifecycle, not just the happy path:

- Register a passkey, sign out, and sign in with it on the same device.
- Register a second passkey and confirm both appear in the account settings.
- Revoke one credential and confirm it can no longer sign in.
- Confirm the fallback login still works for a user with no passkey.

## Key Takeaways

- Passkeys use per-site key pairs; the private key never leaves the user's authenticator.
- Phishing resistance comes from origin binding: a credential only works on the real site.
- In ASP.NET Core, use a library like Fido2NetLib and always verify the server-issued challenge.
- Support multiple credentials per user, name them, and design recovery as carefully as login.
