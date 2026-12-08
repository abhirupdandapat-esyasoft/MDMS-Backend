# Phase 3 Payment Integration

## Provider

Razorpay Test Mode.

No real payment credentials are collected by MDMS.

## Configuration

Razorpay:Enabled
Razorpay:KeyId
Razorpay:KeySecret
Razorpay:WebhookSecret

Secrets must be stored outside Git.

## Endpoints

POST /api/payments/orders

GET /api/payments/orders/{orderId}

## Order creation

1. Authenticate customer.
2. Validate bill ownership.
3. Acquire PostgreSQL transaction lock.
4. Lock and validate the bill.
5. Read payable amount from PostgreSQL.
6. Convert INR to integer paise.
7. Check existing Razorpay orders.
8. Create actual Razorpay Test Mode order.
9. Persist order in PostgreSQL.
10. Return public checkout information.

## Security

The frontend cannot determine the payable amount.

Only customers can create payment orders.

Paid bills cannot receive new orders.

Creating an order does not mark a bill paid.

Razorpay KeySecret and WebhookSecret must never
be returned to the frontend.

## Remaining integration

React Razorpay Checkout.

Payment signature verification.

Captured payment verification.

Webhook authentication and deduplication.

Payment reconciliation.

Payment history and receipts.

## Known limitations

External order creation and PostgreSQL persistence
are not a single atomic transaction.

Ambiguous gateway failures require reconciliation.

Previously attempted orders are blocked until
payment verification is implemented.
