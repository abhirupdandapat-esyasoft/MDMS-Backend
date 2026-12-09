using System.Net;

using MDMS.Api.DTOs.Email;
using MDMS.Api.Models;

namespace MDMS.Api.Common.Notifications;

public static class NotificationEmailBuilder
{
    public static MdmsEmail Build(
        Notification notification,
        User user)
    {
        var title = notification.Title
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Trim();

        if (title.Length > 230)
        {
            title = title[..230];
        }

        var subject = $"MDMS | {title}";

        var safeName =
            WebUtility.HtmlEncode(user.Name);

        var safeTitle =
            WebUtility.HtmlEncode(title);

        var safeMessage =
            WebUtility.HtmlEncode(
                notification.Message);

        var html = $"""
            <!DOCTYPE html>
            <html>
            <body style="margin:0;padding:24px;
                         background:#f1f5f9;
                         font-family:Arial,sans-serif;">

              <div style="max-width:600px;
                          margin:auto;
                          background:#ffffff;
                          border-radius:12px;
                          overflow:hidden;">

                <div style="background:#173b57;
                            color:white;
                            padding:24px;">

                  <h2 style="margin:0;">MDMS</h2>

                  <p style="margin-bottom:0;">
                    Meter Data Management System
                  </p>

                </div>

                <div style="padding:24px;
                            color:#1e293b;">

                  <p>Dear {safeName},</p>

                  <h3>{safeTitle}</h3>

                  <p style="line-height:1.6;">
                    {safeMessage}
                  </p>

                  <p>
                    Sign in to MDMS to view
                    additional information.
                  </p>

                  <p>
                    Regards,<br/>
                    MDMS Notification Service
                  </p>

                </div>

                <div style="padding:16px;
                            background:#f8fafc;
                            color:#64748b;
                            font-size:12px;">

                  This is an automatically generated
                  notification from MDMS.

                </div>

              </div>

            </body>
            </html>
            """;

        var text = $"""
            Dear {user.Name},

            {title}

            {notification.Message}

            Sign in to MDMS for more information.

            Regards,
            MDMS Notification Service
            """;

        return new MdmsEmail(
            user.Email,
            subject,
            html,
            text,
            user.Id,
            notification.Id);
    }
}