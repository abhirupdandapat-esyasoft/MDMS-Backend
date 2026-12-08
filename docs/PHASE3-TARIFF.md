# MDMS Phase 3 Official Tariff

## Tariff Version

MDMS-PHASE3-V1

## Electricity Charges

| Slab          | Rate             |
| ------------- | ---------------- |
| First 100 kWh | INR 3.50 per kWh |
| Next 100 kWh  | INR 4.80 per kWh |
| Above 200 kWh | INR 6.00 per kWh |

- Monthly fixed charge: INR 50
- Electricity tax: 5% of energy plus fixed charge
- Late fee: INR 25
- Due date: 12th of the month following the bill date

## Calculation

Energy = Slab1Charge + Slab2Charge + Slab3Charge

Tax = (Energy + FixedCharge) \* 0.05

Total = Energy + FixedCharge + Tax + LateFee

The total is calculated at full decimal precision and rounded
once to two decimal places using AwayFromZero midpoint rounding.

Stored charge components are reconciled to the final amount.

## Daily Billing

Daily energy charges use cumulative monthly consumption.
Monthly fixed charges are allocated across all calendar days.
Daily tax and energy amounts use cumulative rounding.

The late fee is allocated to the final daily breakdown row.

The sum of daily costs equals the monthly bill total.

## Worked Example

Consumption: 256 kWh

- Slab 1: INR 350
- Slab 2: INR 480
- Slab 3: INR 336
- Energy: INR 1166
- Fixed charge: INR 50
- Tax: INR 60.80
- Total: INR 1276.80
- Overdue total: INR 1301.80

## API

GET /api/billing/tariff

POST /api/billing/tariff/calculate

Both endpoints require authentication.

The calculation endpoint provides a preview and does not
create or modify bills.

## Automated Tests

dotnet test MDMS.slnx

## Implementation

OfficialTariff.cs contains the tariff definition.

TariffService.cs contains the central calculation engine.

BillingMoney.cs contains rounding and paise conversion.

The same tariff engine must be reused by billing, forecasting,
reports and payment amount calculation where applicable.
