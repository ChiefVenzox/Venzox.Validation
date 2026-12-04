using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace Venzox.Validation.Internal
{
    internal static class ExpressionHelper
    {
        /// <summary>
        /// Extracts a dotted member path from a property expression (e.g. <c>x => x.Address.City</c> -> <c>"Address.City"</c>).
        /// </summary>
        public static string GetPropertyPath<T, TProperty>(Expression<Func<T, TProperty>> expression)
        {
            ArgumentNullException.ThrowIfNull(expression);

            var body = expression.Body;
            if (body is UnaryExpression unary &&
                (unary.NodeType == ExpressionType.Convert || unary.NodeType == ExpressionType.ConvertChecked))
            {
                body = unary.Operand;
            }

            if (body is ParameterExpression)
            {
                return string.Empty;
            }

            var members = new Stack<string>();
            var current = body;

            while (current is MemberExpression memberExpression)
            {
                members.Push(memberExpression.Member.Name);
                current = memberExpression.Expression;

                if (current is UnaryExpression innerUnary &&
                    (innerUnary.NodeType == ExpressionType.Convert || innerUnary.NodeType == ExpressionType.ConvertChecked))
                {
                    current = innerUnary.Operand;
                }
            }

            if (members.Count == 0)
            {
                throw new ArgumentException(
                    $"Expression '{expression}' does not refer to a valid property or field.",
                    nameof(expression));
            }

            return string.Join(".", members);
        }
    }
}
