namespace Venzox.Validation.Demo
{
    public class PersonValidator : Validator<Person>
    {
        public PersonValidator()
        {
            RuleFor(p => p.Name).NotEmpty();
            RuleFor(p => p.Email).NotEmpty().EmailAddress();
        }
    }
}
