using MDMS.Api.Common.Notifications;
using MDMS.Api.Models;

using Xunit;

namespace MDMS.Api.Tests;

public sealed class NotificationEmailBuilderTests
{
    [Fact]
    public void Build_PreservesNotificationIdentity()
    {
        var user = new User
        {
            Id = "user-1",
            Name = "Test Customer",
            Email = "customer@example.com"
        };

        var notification = new Notification
        {
            Id = "notification-1",
            UserId = user.Id,
            Title = "Payment successful",
            Message = "Payment of INR 100 received."
        };

        var email = NotificationEmailBuilder.Build(
            notification,
            user);

        Assert.Equal(
            user.Email,
            email.To);

        Assert.Equal(
            user.Id,
            email.UserId);

        Assert.Equal(
            notification.Id,
            email.NotificationId);

        Assert.Equal(
            "MDMS | Payment successful",
            email.Subject);

        Assert.Contains(
            notification.Message,
            email.TextBody);
    }

    [Fact]
    public void Build_EncodesHtmlContent()
    {
        var user = new User
        {
            Name = "<script>alert(1)</script>",
            Email = "customer@example.com"
        };

        var notification = new Notification
        {
            Title = "Alert",
            Message = "<img src=x onerror=alert(1)>"
        };

        var email = NotificationEmailBuilder.Build(
            notification,
            user);

        Assert.DoesNotContain(
            "<script>",
            email.HtmlBody);

        Assert.DoesNotContain(
            "<img src=x",
            email.HtmlBody);

        Assert.Contains(
            "&lt;script&gt;",
            email.HtmlBody);
    }

    [Fact]
    public void Build_RemovesSubjectLineBreaks()
    {
        var user = new User
        {
            Email = "customer@example.com"
        };

        var notification = new Notification
        {
            Title = "Alert\r\nNew header",
            Message = "Test message"
        };

        var email = NotificationEmailBuilder.Build(
            notification,
            user);

        Assert.DoesNotContain(
            "\r",
            email.Subject);

        Assert.DoesNotContain(
            "\n",
            email.Subject);
    }
}