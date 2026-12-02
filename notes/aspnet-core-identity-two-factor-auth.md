# ASP.NET Core Identity Two-Factor Authentication (ASP.NET Core)

Two-factor authentication (2FA) adds a second proof of identity after the password: usually a time-based one-time password (TOTP) from an authenticator app. ASP.NET Core Identity ships the whole flow — secret-key generation, QR-code setup, TOTP verification, and recovery codes — and the pieces are a handful of `UserManager` / `SignInManager` calls. This note covers the authenticator-app flow end to end.

## How TOTP Works

TOTP (RFC 6238) derives a 6-digit code from a shared secret and the current time: both the server and the authenticator app compute `HMAC-SHA1(secret, floor(unixTime / 30))` and truncate it to six digits. The code changes every 30 seconds, the secret never travels after setup, and the server accepts codes from the current window plus a small clock-skew allowance (Identity accepts the neighbouring windows by default). There is no network call at sign-in time — the server just recomputes the code and compares. That is also the weakness to remember: anyone who learns the secret can generate codes forever, which is why the secret is shown exactly once, during setup, and why recovery codes exist for lockout.

## Setting Up an Authenticator App

Setup is a two-step dance: generate the secret, show it to the user as a QR code (and as plain text for manual entry), then verify the first code before enabling 2FA — never enable it on the secret alone, or a mistyped secret locks the user out.

```csharp
public class TwoFactorSetupModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly UrlEncoder _urlEncoder;

    public TwoFactorSetupModel(UserManager<IdentityUser> userManager, UrlEncoder urlEncoder)
    {
        _userManager = userManager;
        _urlEncoder = urlEncoder;
    }

    public string? SharedKey { get; private set; }
    public string? AuthenticatorUri { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return NotFound();

        // Generate the secret if the user has none yet.
        var key = await _userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(key))
        {
            await _userManager.ResetAuthenticatorKeyAsync(user);
            key = await _userManager.GetAuthenticatorKeyAsync(user);
        }

        SharedKey = key;
        var email = await _userManager.GetEmailAsync(user);
        AuthenticatorUri = $"otpauth://totp/{_urlEncoder.Encode("MyApp")}:{_urlEncoder.Encode(email!)}" +
                           $"?secret={key}&issuer={_urlEncoder.Encode("MyApp")}&digits=6";
        // Render AuthenticatorUri as a QR code; show SharedKey as plain text for manual entry.
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string code)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return NotFound();

        // Normalise: authenticator apps show "123 456"; strip spaces and dashes.
        code = code.Replace(" ", string.Empty).Replace("-", string.Empty);

        // Verify the first code BEFORE enabling 2FA.
        if (!await _userManager.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code))
        {
            ModelState.AddModelError(string.Empty, "That code did not match. Try the current code from your app.");
            return Page();
        }

        await _userManager.SetTwoFactorEnabledAsync(user, true);
        return RedirectToPage("./TwoFactorEnabled");
    }
}
```

The `otpauth://` URI is the standard format every authenticator app (Microsoft Authenticator, Google Authenticator, 1Password, Authy) understands: issuer, account name, secret, and digit count. The `TokenOptions.DefaultAuthenticatorProvider` constant is the string `"Authenticator"` — the provider name Identity uses for TOTP throughout.

## Signing In with a TOTP Code

Sign-in with 2FA is a two-request flow. The password check succeeds but returns `RequiresTwoFactor` instead of signing the user in; the second request submits the code:

```csharp
public async Task<IActionResult> OnPostLoginAsync(string email, string password, bool rememberMe)
{
    var result = await _signInManager.PasswordSignInAsync(email, password, rememberMe, lockoutOnFailure: true);
    if (result.Succeeded) return LocalRedirect("/dashboard");
    if (result.RequiresTwoFactor) return RedirectToPage("./LoginWith2fa", new { rememberMe });
    if (result.IsLockedOut) return RedirectToPage("./Lockout");
    ModelState.AddModelError(string.Empty, "Invalid login attempt.");
    return Page();
}

public async Task<IActionResult> OnPostLoginWith2faAsync(string code, bool rememberMe, bool rememberMachine)
{
    // Normalise the code the same way as during setup.
    code = code.Replace(" ", string.Empty).Replace("-", string.Empty);

    var result = await _signInManager.TwoFactorAuthenticatorSignInAsync(code, rememberMe, rememberMachine);
    if (result.Succeeded) return LocalRedirect("/dashboard");
    if (result.IsLockedOut) return RedirectToPage("./Lockout");
    ModelState.AddModelError(string.Empty, "Invalid authenticator code.");
    return Page();
}
```

`TwoFactorAuthenticatorSignInAsync(code, isPersistent, rememberClient)` is the call that matters. The `rememberClient` parameter is the "remember this device" checkbox: when true, Identity sets a persistent `TwoFactorRememberMe` cookie, and later sign-ins from that browser skip the second factor. Treat that cookie as a credential — it is protected by ASP.NET Core Data Protection, but a stolen cookie bypasses 2FA, so only offer "remember this device" on devices the user owns, and never pre-check it.

## Recovery Codes: The Escape Hatch

If the user loses their phone, TOTP alone locks them out permanently. Recovery codes are the answer: single-use codes generated at setup (or on demand) that sign the user in without the authenticator app.

```csharp
// Generate 10 fresh recovery codes (invalidates any previous set).
var recoveryCodes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
// Show them ONCE, ask the user to store them somewhere safe, then forget them.

// How many are left (show a warning when the count is low).
int remaining = await _userManager.CountRecoveryCodesAsync(user);

// Sign in with a recovery code (used by SignInManager's two-factor recovery flow).
var result = await _signInManager.TwoFactorRecoveryCodeSignInAsync(recoveryCode);
```

Three rules for recovery codes: generate them at the same time 2FA is enabled and show them exactly once (they are hashed in the database, like passwords — Identity cannot show them again); regenerate after use, and warn the user when fewer than three remain; and never send recovery codes by email, because the email account is often the same account the attacker is trying to recover. A user who has lost both the phone and the recovery codes needs an admin-assisted reset: `ResetAuthenticatorKeyAsync` plus `SetTwoFactorEnabledAsync(user, false)` is the standard recovery path, and it must be a deliberate, verified support action — not a self-serve button.

## Lockout, Providers, and Checking State

A few `UserManager` calls round out the feature set. `GetValidTwoFactorProvidersAsync(user)` lists the providers available for a user (typically `"Authenticator"` and `"Email"` if email 2FA is configured — Identity ships an email token provider too, though TOTP is the stronger default). `GetTwoFactorEnabledAsync(user)` reports whether 2FA is on. Failed TOTP attempts count toward the same lockout as failed passwords when `lockoutOnFailure: true` is passed to the sign-in call — and the lockout applies to the *user*, not the code, so a brute-force attempt against the 6-digit space (1,000,000 possibilities) is cut off after the configured number of failures (5 by default, with a 5-minute lockout). That lockout is what makes a 6-digit code safe: without it, TOTP would be guessable.

Enabling 2FA changes the sign-in surface for every client of the app — APIs included. API clients that use cookie authentication flow through the same `RequiresTwoFactor` result; clients that use bearer tokens (JWT) need their own second-factor step, because a JWT issued after the password check alone would bypass 2FA entirely. The safe pattern is to issue the token only after the second factor succeeds, and to record a claim (for example, `amr: ["pwd", "otp"]`) so downstream services can tell a fully authenticated token from a password-only one.

## Key Takeaways

- TOTP derives a 6-digit code from a shared secret and the current 30-second window; the server recomputes it, so no network call is needed at sign-in.
- Setup: generate the secret, show it as an `otpauth://` QR code plus plain text, then verify the first code before enabling 2FA — never enable it on the secret alone.
- Password sign-in returns `RequiresTwoFactor`; the second request calls `TwoFactorAuthenticatorSignInAsync(code, isPersistent, rememberClient)`.
- Recovery codes are single-use, shown once, hashed in storage; generate 10 at setup, warn when fewer than 3 remain, and regenerate after use.
- Failed TOTP attempts count toward Identity lockout, which is what makes a 6-digit code safe against guessing.
- The "remember this device" cookie bypasses 2FA on that browser — treat it as a credential and only offer it on devices the user owns.
- For APIs, issue bearer tokens only after the second factor succeeds, and record the authentication methods in a claim so services can tell.
- A user who loses both phone and recovery codes needs an admin-assisted reset (`ResetAuthenticatorKeyAsync` + disabling 2FA) — a deliberate support action, not a self-serve button.
