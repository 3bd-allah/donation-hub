namespace DonationHub.Application.Resources;

// Keys of the texts in SharedResource.resx that are not error codes.
public static class MessageKeys
{
    // General 401 and 403, used when a request is rejected before it reaches a handler.
    public static class Auth
    {
        public const string Unauthorized = "Auth.Unauthorized";
        public const string Forbidden = "Auth.Forbidden";
    }

    public static class Validation
    {
        public const string EmailRequired = "Validation.Email.Required";
        public const string EmailMaxLength = "Validation.Email.MaxLength";
        public const string EmailInvalid = "Validation.Email.Invalid";
        public const string FullNameRequired = "Validation.FullName.Required";
        public const string FullNameMaxLength = "Validation.FullName.MaxLength";
        public const string PasswordRequired = "Validation.Password.Required";
        public const string PasswordMinLength = "Validation.Password.MinLength";
        public const string PasswordUppercase = "Validation.Password.Uppercase";
        public const string PasswordLowercase = "Validation.Password.Lowercase";
        public const string PasswordDigit = "Validation.Password.Digit";
        public const string PasswordSpecialCharacter = "Validation.Password.SpecialCharacter";
        public const string ConfirmPasswordRequired = "Validation.ConfirmPassword.Required";
        public const string ConfirmPasswordMismatch = "Validation.ConfirmPassword.Mismatch";
        public const string RefreshTokenRequired = "Validation.RefreshToken.Required";
        public const string RefreshTokenInvalid = "Validation.RefreshToken.Invalid";
        public const string RoleRequired = "Validation.Role.Required";
        public const string RoleInvalid = "Validation.Role.Invalid";
        public const string PreferredLanguageRequired = "Validation.PreferredLanguage.Required";
        public const string PreferredLanguageInvalid = "Validation.PreferredLanguage.Invalid";
        public const string TitleArRequired = "Validation.TitleAr.Required";
        public const string TitleArMaxLength = "Validation.TitleAr.MaxLength";
        public const string TitleEnRequired = "Validation.TitleEn.Required";
        public const string TitleEnMaxLength = "Validation.TitleEn.MaxLength";
        public const string DescriptionArRequired = "Validation.DescriptionAr.Required";
        public const string DescriptionArMaxLength = "Validation.DescriptionAr.MaxLength";
        public const string DescriptionEnRequired = "Validation.DescriptionEn.Required";
        public const string DescriptionEnMaxLength = "Validation.DescriptionEn.MaxLength";
        public const string GoalAmountRequired = "Validation.GoalAmount.Required";
        public const string GoalAmountGreaterThanZero = "Validation.GoalAmount.GreaterThanZero";
        public const string CurrencyRequired = "Validation.Currency.Required";
        public const string CurrencyInvalid = "Validation.Currency.Invalid";
        public const string EndDateRequired = "Validation.EndDate.Required";
        public const string CategoryIdRequired = "Validation.CategoryId.Required";
        public const string BannerFileNameMaxLength = "Validation.BannerFileName.MaxLength";
        public const string NameArRequired = "Validation.NameAr.Required";
        public const string NameArMinLength = "Validation.NameAr.MinLength";
        public const string NameArMaxLength = "Validation.NameAr.MaxLength";
        public const string NameEnRequired = "Validation.NameEn.Required";
        public const string NameEnMinLength = "Validation.NameEn.MinLength";
        public const string NameEnMaxLength = "Validation.NameEn.MaxLength";
        public const string CampaignIdRequired = "Validation.CampaignId.Required";
        public const string AmountPrecision = "Validation.Amount.Precision";
        public const string DateRangeInvalid = "Validation.DateRange.Invalid";
    }

    public static class Success
    {
        public const string Created = "Success.Created";
        public const string Updated = "Success.Updated";
        public const string Deleted = "Success.Deleted";
        public const string Registered = "Success.Registered";
        public const string LoggedIn = "Success.LoggedIn";
        public const string LoggedOut = "Success.LoggedOut";
        public const string UserCreated = "Success.UserCreated";
        public const string DonationSucceeded = "Success.DonationSucceeded";
    }

    public static class Common
    {
        public const string RequestFailed = "Common.RequestFailed";
        public const string ValidationFailed = "Common.ValidationFailed";
        public const string Unexpected = "Common.Unexpected";
        public const string RateLimited = "Common.RateLimited";
        public const string RateLimitedDetail = "Common.RateLimitedDetail";
        public const string FieldRequired = "Common.FieldRequired";
        public const string InvalidFormat = "Common.InvalidFormat";
        public const string InvalidValue = "Common.InvalidValue";
    }
}
