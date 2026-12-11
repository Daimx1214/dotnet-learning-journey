# Blazor Form Validation

Blazor forms are built around the `EditForm` component, which creates an `EditContext` that tracks field state and validation. Validation
rules usually come from data annotations on the model, wired in with the `DataAnnotationsValidator` component.

## A Basic Validated Form

The model carries the rules, `EditForm` binds to it, and `ValidationMessage` shows the error for one field while
`ValidationSummary` lists all errors.

```csharp
public class Registration
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string Name { get; set; } = "";

    [Required]
    [EmailAddress]
    public string Email { get; set; } = "";

    [Range(18, 120)]
    public int Age { get; set; }
}
```

```razor
<EditForm Model="model" OnValidSubmit="HandleSubmit">
    <DataAnnotationsValidator />
    <ValidationSummary />

    <div>
        <label>Name</label>
        <InputText @bind-Value="model.Name" />
        <ValidationMessage For="() => model.Name" />
    </div>

    <div>
        <label>Email</label>
        <InputText @bind-Value="model.Email" />
        <ValidationMessage For="() => model.Email" />
    </div>

    <button type="submit">Register</button>
</EditForm>

@code {
    private readonly Registration model = new();

    private void HandleSubmit()
    {
        // Runs only when every validation rule passes.
    }
}
```

## Submit Callbacks

`OnValidSubmit` fires only when validation passes, `OnInvalidSubmit` when it fails, and `OnSubmit` always fires but then validation is
your responsibility. Prefer `OnValidSubmit` for normal forms.

## Field State and CSS Classes

The `EditContext` tracks whether each field is modified, valid, or invalid, and Blazor applies CSS classes such as `modified`,
`valid`, and `invalid` to inputs automatically. Styling those classes gives immediate visual feedback without extra code.

## Custom Validation

For rules annotations cannot express, implement `IValidatableObject` on the model, write a custom `ValidationAttribute`, or add messages
manually through a `ValidationMessageStore` tied to the `EditContext`. The last option suits server-side checks, for example
reporting that an email is already registered.

```csharp
private void CheckEmail(EditContext context)
{
    var store = new ValidationMessageStore(context);
    store.Clear();
    if (EmailAlreadyTaken(model.Email))
    {
        store.Add(() => model.Email, "This email is already registered.");
    }
    context.NotifyValidationStateChanged();
}
```

## Pitfalls and When to Use

- Without `DataAnnotationsValidator`, annotations are ignored and
  every submit looks valid.
- Client-side validation is a convenience only; always re-validate on
  the server, because requests can bypass the UI entirely.
- `InputNumber` and friends report parse errors as validation
  messages; keep the model property nullable if empty input is valid.
- Validation runs on submit and as fields change; expensive checks
  belong behind a submit or a debounce, not every keystroke.
- In Blazor Web Apps with static server rendering, form handling uses
  enhanced navigation and antiforgery tokens; keep the generated `FormName` attributes intact.

## Key Takeaways

- `EditForm` plus an `EditContext` drive Blazor validation.
- `DataAnnotationsValidator` activates data annotation rules.
- `OnValidSubmit` runs only when the whole model is valid.
- `ValidationMessage` and `ValidationSummary` display errors.
- Always repeat validation on the server; the UI is not a boundary.
