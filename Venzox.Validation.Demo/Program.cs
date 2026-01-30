using System;

namespace Venzox.Validation.Demo
{
    class Program
    {
        static void Main(string[] args)
        {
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
        }
    }
}
