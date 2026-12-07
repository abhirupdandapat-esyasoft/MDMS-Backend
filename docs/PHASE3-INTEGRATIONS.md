# MDMS Phase 3 External Integrations

## Razorpay

- Environment: Test Mode only
- Currency: INR
- Amount unit: Paise
- Authentication: HTTP Basic Authentication
- Transport: HTTPS
- Client: ASP.NET Core IHttpClientFactory
- No actual financial transactions

## Razorpay Configuration

Configure through ASP.NET Core User Secrets:

- Razorpay:Enabled
- Razorpay:KeyId
- Razorpay:KeySecret
- Razorpay:WebhookSecret

## Razorpay Verification

Run from the backend repository:

dotnet run --project src/MDMS.Api/MDMS.Api.csproj --no-launch-profile -- --test-razorpay

The verifier creates and fetches an actual Razorpay test order.

## Email

- Provider: Gmail SMTP
- Library: MailKit
- Port: 587
- Authentication: Gmail App Password

Verification:

dotnet run --project src/MDMS.Api/MDMS.Api.csproj --no-launch-profile -- --test-email

## SMS

- Provider: TextBee
- Gateway: Registered Android device
- Approved recipient restriction
- One-minute cooldown per recipient
- Maximum 20 application attempts per UTC day
- Database-backed notification preferences

Test endpoint:

POST /api/profile/sms/test

Gateway acceptance does not guarantee final SMS delivery.

## Security Rules

- Never commit integration credentials.
- Never expose Razorpay secrets to React.
- Reject live Razorpay keys.
- Never collect actual card information.
- Verify payment status on the backend.
- Verify webhook signatures.
- Prevent duplicate payment processing.

## Verification Status

Record actual Razorpay, Gmail and TextBee test results
after completing local verification.
