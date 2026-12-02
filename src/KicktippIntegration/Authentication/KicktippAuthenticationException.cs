namespace KicktippIntegration.Authentication;

public sealed class KicktippAuthenticationException() : UnauthorizedAccessException(
    "Kicktipp rejected the session or denied access. Check the account and renew its login cookie if needed.");
