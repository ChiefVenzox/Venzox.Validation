using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace Venzox.Validation
{
    public abstract class Validator<T> : IValidator<T>
    {
        private readonly List<Rule<T>> _rules = new List<Rule<T>>();

        public ValidationResult Validate(T instance)
        {
            var result = new ValidationResult();
            foreach (var rule in _rules)
            {
                rule.Validate(instance, result);
            }
            return result;
        }

        protected Rule<T, TProperty> RuleFor<TProperty>(Expression<Func<T, TProperty>> expression)
        {
            var rule = new Rule<T, TProperty>(expression);
            _rules.Add(rule);
            return rule;
        }
    }
}
