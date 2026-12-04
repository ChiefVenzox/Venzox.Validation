namespace Venzox.Validation
{
    /// <summary>
    /// Controls how rule execution proceeds when a validation rule fails.
    /// </summary>
    public enum CascadeMode
    {
        /// <summary>
        /// Continues executing remaining validation rules even after a failure (Default).
        /// </summary>
        Continue = 0,

        /// <summary>
        /// Stops executing subsequent rules immediately upon the first failure.
        /// </summary>
        Stop = 1
    }

    /// <summary>
    /// Specifies which validators in a rule chain a condition (<c>When</c> / <c>Unless</c>) applies to.
    /// </summary>
    public enum ApplyConditionTo
    {
        /// <summary>
        /// Applies the condition to all validators defined in the rule chain so far (Default).
        /// </summary>
        AllValidators = 0,

        /// <summary>
        /// Applies the condition only to the immediately preceding validator in the rule chain.
        /// </summary>
        CurrentValidator = 1
    }
}
