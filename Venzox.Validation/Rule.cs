using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace Venzox.Validation
{
    public abstract class Rule<T>
    {
        public abstract void Validate(T instance, ValidationResult result);
    }

    public class Rule<T, TProperty> : Rule<T>
    {
        private readonly Expression<Func<T, TProperty>> _propertyExpression;
        private readonly List<IValidationRule<TProperty>> _validationRules = new List<IValidationRule<TProperty>>();

        public Rule(Expression<Func<T, TProperty>> propertyExpression)
        {
            _propertyExpression = propertyExpression;
        }

        public override void Validate(T instance, ValidationResult result)
        {
            var propertyValue = _propertyExpression.Compile()(instance);
            var propertyName = GetPropertyName(_propertyExpression);

            foreach (var validationRule in _validationRules)
            {
                if (!validationRule.IsValid(propertyValue))
                {
                    result.Errors.Add(new ValidationError(propertyName, validationRule.ErrorMessage));
                }
            }
        }

        public Rule<T, TProperty> AddRule(IValidationRule<TProperty> validationRule)
        {
            _validationRules.Add(validationRule);
            return this;
        }

        private string GetPropertyName(Expression<Func<T, TProperty>> propertyExpression)
        {
            if (propertyExpression.Body is MemberExpression memberExpression)
            {
                return memberExpression.Member.Name;
            }

            if (propertyExpression.Body is UnaryExpression unaryExpression && unaryExpression.Operand is MemberExpression unaryMemberExpression)
            {
                return unaryMemberExpression.Member.Name;
            }

            throw new ArgumentException("Invalid property expression");
        }
    }
}
