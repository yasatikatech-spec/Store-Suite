Run the purchase-order correction regression checks with:

```sh
dotnet run --project tests/PurchaseOrderCorrectionChecks
```

This dependency-free executable exercises the application service with in-memory repository stubs and exits with an error when an assertion fails. It covers received stock deltas, product replacement, pricing, historical sale/estimate/adjustment protections, malformed lines, funding validation, and draft editing. It does not connect to a database or verify EF persistence or browser interactions.
