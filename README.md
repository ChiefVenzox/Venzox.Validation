# Venzox.Validation

Venzox.Validation is a simple, fluent validation framework for .NET.

## How to use

1.  Create a class that you want to validate.

```csharp
public class Person
{
    public string? Name { get; set; }
    public string? Email { get; set; }
}
```

2.  Create a validator class that inherits from `Venzox.Validation.Validator<T>`.

```csharp
public class PersonValidator : Validator<Person>
{
    public PersonValidator()
    {
        RuleFor(p => p.Name).NotEmpty();
        RuleFor(p => p.Email).NotEmpty().EmailAddress();
    }
}
```

3.  Use the validator to validate an instance of your class.

```csharp
var person = new Person
{
    Name = "",
    Email = "invalid-email"
};

var validator = new PersonValidator();
var result = validator.Validate(person);

if (!result.IsValid)
{
    foreach (var error in result.Errors)
    {
        Console.WriteLine($"Error on property '{error.PropertyName}': {error.ErrorMessage}");
    }
}
else
{
    Console.WriteLine("Person is valid!");
}
```

## How to build

You can build the project using the following command:

```
dotnet build
```

## How to run the demo

You can run the demo application using the following command:

```
dotnet run --project Venzox.Validation.Demo/Venzox.Validation.Demo.csproj
```
