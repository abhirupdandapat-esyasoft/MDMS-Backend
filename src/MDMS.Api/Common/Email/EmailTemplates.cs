using System.Net;
using MDMS.Api.DTOs.Email;

namespace MDMS.Api.Common.Email;

public static class EmailTemplates
{
    public static MdmsEmail CreateTestEmail(
        string recipient)
    {
        var content = """
            <h2>Email integration successful</h2>

            <p>
                Your MDMS backend has successfully
                submitted an email through Gmail SMTP.
            </p>

            <p>
                MailKit and the SMTP configuration
                are working.
            </p>
            """;

        return new MdmsEmail(
            To: recipient,
            Subject: "MDMS - SMTP verification",
            HtmlBody: Wrap(content),
            TextBody:
                "MDMS SMTP verification email. " +
                "Your backend email integration is working."
        );
    }

    public static MdmsEmail CreateCredentialsEmail(
        string recipient,
        string name,
        string temporaryPassword,
        string roleName,
        string frontendBaseUrl,
        string? userId = null)
    {
        var loginUrl = BuildFrontendUrl(
            frontendBaseUrl,
            "login");

        var content = $$"""
            <h2>Welcome to MDMS</h2>

            <p>Hello {{Encode(name)}},</p>

            <p>
                Your Meter Data Management System
                account has been created.
            </p>

            <div style="background:#f1f5f9;
                        padding:18px;
                        border-radius:8px;">

                <p><strong>Role:</strong>
                    {{Encode(roleName)}}</p>

                <p><strong>Email:</strong>
                    {{Encode(recipient)}}</p>

                <p><strong>Temporary password:</strong>
                    {{Encode(temporaryPassword)}}</p>

            </div>

            <p>
                Please change your temporary password
                after signing in.
            </p>

            {{Button(loginUrl, "Sign in to MDMS")}}

            <p>
                Do not share your account credentials.
            </p>
            """;

        var text = $"""
            Welcome to MDMS

            Hello {name},

            Your account has been created.

            Role: {roleName}
            Email: {recipient}
            Temporary password: {temporaryPassword}

            Sign in: {loginUrl}

            Please change your temporary password
            after signing in.
            """;

        return new MdmsEmail(
            To: recipient,
            Subject: "MDMS - Your account credentials",
            HtmlBody: Wrap(content),
            TextBody: text,
            UserId: userId
        );
    }

    public static MdmsEmail CreatePasswordResetEmail(
        string recipient,
        string name,
        string rawToken,
        string frontendBaseUrl,
        int expiryMinutes,
        string? userId = null)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            throw new ArgumentException(
                "A reset token is required.",
                nameof(rawToken));
        }

        if (expiryMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(expiryMinutes));
        }

        var resetUrl = BuildFrontendUrl(
            frontendBaseUrl,
            "reset-password/" +
            Uri.EscapeDataString(rawToken));

        var content = $$"""
            <h2>Reset your password</h2>

            <p>Hello {{Encode(name)}},</p>

            <p>
                We received a request to reset
                your MDMS password.
            </p>

            {{Button(resetUrl, "Reset password")}}

            <p>
                This link expires in
                {{expiryMinutes}} minutes
                and can only be used once.
            </p>

            <p>
                If you did not request a password reset,
                you can ignore this email.
            </p>

            <p style="font-size:12px;
                      overflow-wrap:anywhere;">
                {{Encode(resetUrl)}}
            </p>
            """;

        var text = $"""
            Hello {name},

            Reset your MDMS password using this link:

            {resetUrl}

            This link expires in {expiryMinutes} minutes
            and can only be used once.

            Ignore this email if you did not request it.
            """;

        return new MdmsEmail(
            To: recipient,
            Subject: "MDMS - Password reset request",
            HtmlBody: Wrap(content),
            TextBody: text,
            UserId: userId
        );
    }

    private static string Wrap(string content)
    {
        return $$"""
            <!DOCTYPE html>
            <html lang="en">
            <body style="margin:0;
                         background:#eef2f7;
                         font-family:Arial,sans-serif;
                         color:#1e293b;">

                <div style="max-width:600px;
                            margin:30px auto;
                            background:white;
                            border-radius:12px;
                            overflow:hidden;">

                    <div style="background:#2563eb;
                                padding:24px;
                                color:white;">

                        <h1 style="margin:0;">MDMS</h1>

                        <p style="margin-bottom:0;">
                            Meter Data Management System
                        </p>

                    </div>

                    <div style="padding:28px;
                                line-height:1.6;">

                        {{content}}

                    </div>

                    <div style="background:#f8fafc;
                                padding:18px;
                                font-size:12px;
                                color:#64748b;
                                text-align:center;">

                        Automated message from MDMS.
                        Please do not reply.

                    </div>

                </div>

            </body>
            </html>
            """;
    }

    private static string Button(
        string url,
        string label)
    {
        return $$"""
            <p style="margin:24px 0;">
                <a href="{{Encode(url)}}"
                   style="background:#2563eb;
                          color:white;
                          text-decoration:none;
                          padding:12px 22px;
                          border-radius:6px;
                          display:inline-block;">

                    {{Encode(label)}}

                </a>
            </p>
            """;
    }

    private static string Encode(string value)
    {
        return WebUtility.HtmlEncode(value);
    }

    private static string BuildFrontendUrl(
        string baseUrl,
        string relativePath)
    {
        if (!Uri.TryCreate(
                baseUrl,
                UriKind.Absolute,
                out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps
                && !(uri.Scheme == Uri.UriSchemeHttp
                     && uri.IsLoopback))
            || uri.AbsolutePath != "/"
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment)
            || !string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new InvalidOperationException(
                "Invalid frontend base URL.");
        }

        return new Uri(
            uri,
            relativePath).AbsoluteUri;
    }
}