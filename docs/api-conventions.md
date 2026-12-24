
# MiPos - API Conventions

## 1. General Principles

- Use REST conventions.
- Use ASP.NET Core Controllers.
- Use JSON as the primary data exchange format.
- Use English for endpoints and property names.
- Use appropriate HTTP methods and status codes.
- Use traditional method bodies for controller actions.
- Keep controllers lightweight and delegate business operations to the Application layer.
- Avoid unnecessary response wrappers and abstractions.

## 2. API Versioning

Use URL-based versioning.

Base path:

    /api/v1/

Do not introduce additional API versions until breaking
changes require them.

## 3. Endpoint Naming

Use plural resource names and kebab-case.

Expose only operations that support a documented workflow.

Examples:

    /api/v1/businesses
    /api/v1/branches
    /api/v1/products
    /api/v1/categories
    /api/v1/orders
    /api/v1/restaurant-tables
    /api/v1/sales
    /api/v1/payment-methods
    /api/v1/cash-registers
    /api/v1/cash-register-sessions
    /api/v1/typologies

Use explicit action endpoints for business operations
that cannot be represented naturally as CRUD.

Examples:

    POST /api/v1/orders/{orderId}/cancel
    POST /api/v1/orders/{orderId}/charge
    POST /api/v1/cash-register-sessions/open
    POST /api/v1/cash-register-sessions/{cashRegisterSessionId}/close
    POST /api/v1/fiscal-documents/{fiscalDocumentId}/retry

Avoid generic endpoints such as:

    /api/v1/products/create
    /api/v1/products/get-all
    /api/v1/products/update

### Controller Actions and Service Methods

Name controller actions after the operation and the resource. Include the
criterion when a required identifier scopes the result. For example,
`GetBranchesByBusinessId` lists branches for one business, `GetBranchById`
retrieves a single branch, and `CreateBranch` creates a branch. Use
`GetTypologies` for a collection with an optional `groupId` filter.

Use the same descriptive name in the application service interface and
implementation, with the `Async` suffix for asynchronous methods. For
example, `GetBranchesByBusinessId` calls `GetBranchesByBusinessIdAsync`.

Name identifier parameters for the resource they identify, such as
`businessId`, `branchId`, and `typologyId`. In nested routes, use the
parent resource's identifier when the route is scoped to that parent.
For example, `/api/v1/businesses/{businessId}` uses `businessId`,
and `/api/v1/branches/{branchId}` uses `branchId`.

Keep the identifier name consistent across the route template, controller
action, and service method. For `CreatedAtAction`, reference the detail action
with `nameof` and match its route parameter name in the route values so
the `Location` header resolves to the new resource.

## 4. HTTP Methods

- GET: Retrieve resources.
- POST: Create resources or execute business operations.
- PUT: Replace or update a complete resource.
- PATCH: Partially update a resource when justified.
- DELETE: Remove or deactivate a resource when allowed.

Historical commercial transactions must not be physically
deleted through standard CRUD operations.

## 5. HTTP Status Codes

Use standard HTTP status codes:

- 200 OK: Successful operation with a response.
- 201 Created: Resource successfully created.
- 204 No Content: Successful operation without a response.
- 400 Bad Request: Invalid request or input validation failure.
- 401 Unauthorized: Missing or invalid authentication.
- 403 Forbidden: Insufficient permissions.
- 404 Not Found: Resource not found or not accessible.
- 409 Conflict: Duplicate resource, concurrency conflict,
  or incompatible current business state.
- 422 Unprocessable Content: Valid request that cannot be
  processed due to semantic business validation.
- 500 Internal Server Error: Unexpected server failure.
- 503 Service Unavailable: Temporarily unavailable service.

Do not return HTTP 200 for failed operations.

Use the Location header when returning 201 Created
for a resource with a retrieval endpoint.

## 6. Successful Responses

Return business JSON responses as `ApiResponse<T>` from the API layer.
Set `data` to the response DTO or collection and `error` to null.
Construct successful responses explicitly in controllers.
Use `List<T>` as the default collection type for query results.

Example:

    GET /api/v1/products/{productId}

    {
      "data": {
        "id": "8e6ef72c-b481-4d04-a659-d53126d12920",
        "name": "Executive Lunch",
        "price": 18000,
        "isActive": true
      },
      "error": null
    }

The envelope contains only `data` and `error`. OpenAPI, Scalar
and health use their own infrastructure response formats.

Never expose EF Core entities directly.

## 7. Error Responses

Return the actual HTTP error status. For business errors, set
`data` to null and `error` to an `ApiError`.

Example:

    {
      "data": null,
      "error": {
        "title": "Caja abierta",
        "message": "La caja ya tiene una sesión activa.",
        "traceId": "00-ab123456..."
      }
    }

Error guidelines:

- Use centralized exception handling.
- Use `title` and `message` for a short title and a safe user-facing
  message in Spanish.
- Use the same envelope for automatic HTTP 400 validation responses
  and HTTP errors under `/api` generated without a response body.
- Preserve ASP.NET Core's handling of cancelled requests.
- Include a trace identifier for troubleshooting.
- Never expose stack traces, SQL statements, credentials,
  or sensitive internal information.

The frontend uses the HTTP status for programmatic handling and displays
the title and message to the user.

## 8. Validation

Validation responsibilities:

API:
- Request format.
- Required fields.
- Data types.
- Basic input validation.

Application:
- Resource existence.
- Business ownership.
- User permissions.
- Cross-entity validation.
- Business operation preconditions.

Domain:
- Business invariants.
- Valid state transitions.
- Critical business rules.

Prefer native .NET validation mechanisms initially.

Do not introduce additional validation libraries unless
their use provides meaningful value.

## 9. Pagination

Use pagination for potentially large collections.

Example:

    GET /api/v1/products?page=1&pageSize=20

Response:

    {
      "items": [],
      "page": 1,
      "pageSize": 20,
      "totalCount": 0,
      "totalPages": 0
    }

Default values:

- page: 1
- pageSize: 20
- maximum pageSize: 100

Use deterministic ordering when applying pagination.

Small and bounded catalogs, such as typologies or
payment methods, do not require pagination.

A reusable pagination result model is allowed.

## 10. Filtering and Sorting

Use query parameters for filtering.

Examples:

    GET /api/v1/products?search=burger
    GET /api/v1/products?categoryId={categoryId}&isActive=true
    GET /api/v1/orders?status=OPEN
    GET /api/v1/sales?fromDate=2026-11-01&toDate=2026-11-30

Use explicit supported sorting fields.

Example:

    GET /api/v1/products?sortBy=name&sortDirection=asc

Do not expose unrestricted database queries or arbitrary
entity property filtering.

## 11. JSON Conventions

- Use camelCase for JSON property names.
- Represent UUID identifiers as strings.
- Represent typology `id` and `groupId` as JSON numbers. Use an integer
  `groupId` query parameter to filter the catalog and an integer path
  identifier to retrieve an individual typology.
- Represent monetary amounts as JSON numbers.
- Use consistent enum serialization.
- Use ISO 8601 for dates and timestamps.
- Return UTC timestamps for absolute instants.
- Interpret business date filters using the applicable
  business or branch time zone.

Represent operational enum values using descriptive
string values instead of numeric enum indexes.

Example:

    {
      "status": "OPEN",
      "createdAt": "2026-11-24T15:00:00Z",
      "totalAmount": 25000
    }

Use decimal in C# for monetary calculations.

## 12. Authentication and Authorization

Authentication must support local operation without
internet access.

Authorization must be enforced by the backend.

- Apply the required JWT permissions on protected endpoints.
- The MVP endpoints for users, branches, POS settings and products use the frontend
  headers as their data scope. They do not verify scope membership against
  the authenticated account. Other business routes check the JWT business.
- Do not expose passwords, password hashes, tokens,
  or authentication secrets.

POST `/api/v1/auth/login` accepts `username` and `password` over HTTPS.
The server looks up the globally unique username and uses the business
associated with that account.
Success returns `data.accessToken` in the standard envelope.
Invalid credentials return a generic 401.

Send the JWT in `Authorization: Bearer <accessToken>` on protected requests.
The default lifetime is 12 hours. The token carries the role and permissions
at issuance, and those claims apply until it expires. Business routes
check ownership using the authenticated business claim. Access to protected
endpoints requires a valid JWT. User administration also requires the
`USERS_AND_ROLES_MANAGE` permission claim.

After login, call `GET /api/v1/profile` with the JWT and without scope
headers. The profile returns `businessId`, the account's assigned `branchId`
(null for the owner), and `branches` with each available branch's `id` and
`name`. The owner receives all active branches of the business. Other users
receive their assigned branch if it is active. The list is ordered by name
and ID. Use `businessId` for `X-Business-Id` and the selected branch ID for
`X-Branch-Id`. Clients can select `branches[0].id` by default when the list
has entries. The profile also includes `roleName` and `permissions`, ordered
by code.
Send `username`, `firstName`, `lastName`, and `email` to `PUT /api/v1/profile`.
Use `PUT /api/v1/profile/password` for `currentPassword` and `newPassword`.
Both routes identify the user from the JWT.
Successful updates return `data: true`. A duplicate username returns 409
and an incorrect current password returns 422. Existing JWTs remain valid until
their original expiration after a password change.

### Initial restaurant tables

Each member of `branches` in `POST /api/v1/businesses` and the body of
`POST /api/v1/branches` accept `tableCount`. With `usesTables: true`,
a positive count creates that many active tables in the new branch,
starting at Mesa 1. The count defaults to zero and has a limit of 1000
per request. A positive count with `usesTables: false` returns 422.
The branch and its tables are saved together.

### Cash register opening

Each new branch receives a main cash register. Both operations require
`X-Business-Id` and `X-Branch-Id` and validate the user's access to the branch.

- `GET /api/v1/cash-register-sessions/current` (GetCurrentCashRegisterSession)
  returns the current session in `data`, or `data: null` if the branch has no open session.
  A session includes `summary` with `totalSold`, `cashSales`, `transferSales`,
  `manualIncome`, `manualWithdrawals`, and `expectedCash`. Sales totals use
  confirmed sales. Payment totals use approved cash or bank transfer payments
  net of reversals. Expected cash is the opening amount plus net cash payments
  and manual income, minus manual withdrawals.
- `POST /api/v1/cash-register-sessions` (OpenCashRegisterSession) accepts only
  `openingAmount`. The amount is nonnegative and admits up to two decimal places.
  The authenticated user is both the opener and responsible user. If the
  branch has no main register yet, the server creates it with the session.

Opening returns 201 with the session in `data`, including `id`,
`cashRegisterId`, `cashRegisterName`, `openedByUserId`, `responsibleUserId`,
`responsibleUserName`, `status`, `openingAmount`, and `openedAt`.
An already open register returns 409.

### Manual cash register movements

Use the same business and branch scope as cash register opening.

- `GET /api/v1/cash-register-sessions/{sessionId}/movements`
  (GetCashRegisterMovements) returns manual movements in `data`, newest first.
- `POST /api/v1/cash-register-sessions/{sessionId}/movements`
  (CreateCashRegisterMovement) records a movement for an open session and
  returns 201 with the movement in `data`. The request includes
  `movementTypeId` (24 for manual income or 25 for withdrawal), a positive
  `amount` with up to two decimals, and a `reason`. The server records the
  authenticated user and operation time.

This flow records manual cash movements. The available cash balance and sales
payments are outside this operation.

### Cash register closing

For the superadmin listing their own business with `GET /api/v1/branches`,
each branch includes `openCashRegisterSession`. It contains `id`, `openedAt`,
`responsibleUserId`, and `responsibleUserName` when the active branch's main
register has an open session. Otherwise it is null. To close from the list,
send the session ID in the URL and that branch's ID in `X-Branch-Id`.
Refreshing the list after closing clears the open-session entry.

`POST /api/v1/cash-register-sessions/{sessionId}/close` (CloseCashRegisterSession)
accepts a nonnegative `countedCash`, a required `closingReasonId`, and `notes`.
Load active options from `GET /api/v1/typologies?groupId=13`.
When the reason is `OTHER` (43), require a nonblank comment in `notes`.
Notes are optional for the other reasons.

```json
{
  "countedCash": 85000,
  "closingReasonId": 43,
  "notes": "Fue necesario cerrar antes de lo previsto."
}
```

The API recalculates the closing summary and returns the closed session in
`data`, including `closedByUserId`, `closedAt`, `countedCash`,
`closingDifference`, `closingReasonId` and `notes`. An invalid or inactive
reason or a missing comment for `OTHER` returns 422. An already closed
session returns 409. The current-session endpoint returns `data: null`
after closing until a new shift opens.

### Restaurant table management

`GET /api/v1/tables` (GetTables) returns all tables for the active branch in
`data`, including inactive tables, ordered by `sortOrder` and then `code`.
Table operations require `X-Business-Id` and `X-Branch-Id` and validate
that the branch is available to the authenticated user.

`POST /api/v1/tables` (CreateTables) requires `SETTINGS_ACCESS` and accepts
only `tableCount` (1 through 1000). The branch must have table management
enabled. The API creates the tables together, appends them in display order,
and generates distinct codes and names. It returns 201 with the created tables
in `data`. The count represents new tables to add to the branch.

`PUT /api/v1/tables/{tableId}` (UpdateTable) requires `SETTINGS_ACCESS` and
accepts `code`, `name`, `sortOrder`, `isActive`, and the last read `version`.
It returns the updated table with its new version in `data`. Duplicate codes
within the branch and stale versions return 409. Table occupancy is derived
from orders and is outside these configuration operations.

### Selling catalog and table orders

These endpoints use the authenticated user's business and branch scope.

- `GET /api/v1/products/sellable` (GetSellableProducts) returns categories
  in `data` with an embedded `products` list. Products and fixed combos
  must be active, sellable, and priced in the selected branch's price scope.
  Categories with zero matching items are omitted. `search` accepts a name
  or exact barcode, and `categoryId` filters the categories.
- `GET /api/v1/tables/operation` (GetOperationTables) returns active tables
  ordered for the POS. Each row includes `isAvailable` and `currentOrder`.
  An open order includes its active lines and total. A free table has
  `currentOrder: null`.
- `POST /api/v1/orders` (CreateOrder) accepts `tableId` and a nonempty
  `items` list of `productId` and `quantity`. It creates an open dine-in
  order and its lines together and returns 201 with the order in `data`.
  The API freezes the effective price, optional barcode and combo composition.
  An already occupied table returns 409. The line total is quantity times
  unit price, rounded to two decimals for the initial table assignment flow.

### Takeaway and packaging on orders

Order responses, including `currentOrder` on operation tables, include
`orderTypeId`, `productsSubtotal`, `packagingCharge`, `total`, and
`categorySummary`. A category entry contains `categoryId`, `name`, and
the summed `quantity` of active lines. The category ID and name are stored
when the line is added. Each line includes `isTakeaway`.

Create an order with `orderTypeId: 21` (default) and `tableId` for dine-in
or `orderTypeId: 22` without a table for takeaway. Item requests can include
`isTakeaway`. All lines in a takeaway order are marked automatically.

- `PATCH /api/v1/orders/{orderId}/items/{itemId}` (EditOrderItem) accepts
  `quantity` and/or `isTakeaway` and preserves the line's unit price and author.
- `PATCH /api/v1/orders/{orderId}/takeaway` (SetOrderTakeaway) accepts
  `{ "isTakeaway": true }` or false and applies it to all active lines.
  A dine-in order keeps its table and type when all its lines are marked.
- `DELETE /api/v1/orders/{orderId}` (CancelOrder) marks an open order as
  canceled and releases its table. These operations return the full order.

Packaging uses the current branch settings. If enabled and at least one unit
is marked, the fee is charged once for `PER_ORDER`, or multiplied by the
marked quantity for `PER_TAKEAWAY_UNIT`. Checkout uses the same calculation
and stores the applied charge and rate in the sale.

### Editing open orders

- `POST /api/v1/orders/{orderId}/items` (AddOrderItem)
  adds one line. The body has `productId`, `quantity`, and optional `notes`.
  The line uses the effective price at the time it is added.
- `DELETE /api/v1/orders/{orderId}/items/{itemId}`
  (RemoveOrderItem) cancels an active line and excludes it from the order total.
  The order stays open after removing its last line.
- Both operations return the updated order with its incremented `version`
  in `data`. The server handles version checks internally. A concurrent
  write or an order that is no longer open returns 409.

Creating an order and adding a line require `X-Device-DateTime` in ISO 8601
with an offset or UTC designator, for example `2026-12-22T14:35:00-05:00`.
An invalid or missing header returns 400. The server records the authenticated
user's ID, name, and role and normalizes the device timestamp to UTC.
Order responses, including `currentOrder.items` in `GetOperationTables`,
return `addedBy.userId`, `addedBy.name`, `addedBy.roleName`, and `addedAt`.
Existing lines can have null name, role, and device timestamp.

### Payment for an order

`POST /api/v1/orders/{orderId}/payments` (PayOrder) uses the authenticated
user and the active business and branch scope. It accepts one payment:

- Cash uses `{ "paymentMethodCode": "CASH", "amountReceived": 40000 }`.
  Omitting the method selects cash.
- Bank transfer uses `{ "paymentMethodCode": "BANK_TRANSFER" }`. The
  cashier confirms receipt, and the received-cash and change fields are null.

The backend resolves the open cash register session and takes the
payment amount from the active stored order lines.

The sale, its line snapshots, the approved payment, and the closure of
the order are stored together. The sale and payment reference the same
cash register session. The response is 201 with `orderId`, `saleId`,
`paymentId`, `cashRegisterSessionId`, `paymentMethodCode`, `amountPaid`, `amountReceived`,
`changeGiven`, and `currencyCode` in `data`. A closed order, a concurrent
write, or a missing open session returns 409. Insufficient cash returns 422.

### Business registration modes

`POST /api/v1/businesses` accepts `inventoryMode` (0 Disabled, 1 Shared,
2 PerBranch) and `priceMode` (0 Shared, 1 PerBranch). Both default to 0 when
omitted. Registration and business details return both modes. The frontend
keeps the modes read-only after registration.

### Products

All `/api/v1/products` endpoints require `X-Business-Id` to select the shared
product catalog. A missing or invalid header returns 400. Creating or updating
a product also requires `CATALOG_ACCESS`.

`POST /api/v1/products` and `PUT /api/v1/products/{productId}` accept the
product's current sale price in the `price` field, in the business currency.
In shared mode the price belongs to the business. In per-branch mode provide
`X-Branch-Id` to set or read that branch's price. A missing branch price
returns `null`. A catalog update without a branch leaves branch prices as-is.
Sending a null price with a branch clears that branch's price.

Sellable products require a category and, in shared mode, a price. Prices
must be positive with up to four decimal places. A category must belong to the business selected by the header and
be active when first assigned to a product. A non-sellable product may
omit both category and price. An active unit of measure is required.
When `productTypeId` is omitted or null, POST uses Product (12) and PUT
keeps the current type. Explicit values must be active Product or Service
typologies.

The PUT includes the full editable product, with `isActive` used to
activate or deactivate it. Use `null` to clear optional values. Barcodes
are strings that retain leading zeroes and are unique per business when
provided. The list supports `search` by name and the `categoryId` and
`isActive` filters.
Results are ordered by name and then identifier.

Use `GET /api/v1/products/by-barcode?barcode=00123` to find a product by
its exact barcode in the business selected by the header. The barcode is required
and accepts up to 100 characters. The endpoint returns 404 when the
business has no matching product.

### Inventory balances

Product GET endpoints include the shared balance or accept `X-Branch-Id`
to select a branch balance in per-branch mode. The balance provides
`tracksInventory` and `inventoryQuantity`. A product without a balance
record returns `false` and `null`. POST and PUT accept the same fields. A
request that changes an existing product's tracking or balance requires
`X-Branch-Id`. On creation, the branch is also required if tracking is enabled
or a quantity is supplied. The first activation requires an initial quantity,
which can be zero. To change only the catalog, omit both fields.

`inventoryQuantity` is an absolute balance. Entering 15 when the current
balance is 20 records an adjustment of -5. Sending `tracksInventory: false`
with the branch disables tracking and keeps the balance and history.
Omit the quantity when disabling tracking. An existing balance is reused
when tracking is reenabled without a quantity.

The following endpoints require both `X-Business-Id` and `X-Branch-Id`.

| Endpoint | Behavior |
| --- | --- |
| `GET /api/v1/inventory` | Paginated product balances and tracking flags for the configured scope. |
| `GET /api/v1/inventory/{productId}/movements` | Paginated history for the configured balance, with the originating `branchId`. |
| `POST /api/v1/inventory/{productId}/movements` | Create a manual movement for a tracked product. Requires `CATALOG_ACCESS`. |

Lists accept `page` and `pageSize`. Manual movements take `movementTypeId`,
`quantity`, and optional `reason`. Use 29 for an inbound quantity to add,
30 for an outbound quantity to subtract, or 31 for an adjustment to an
absolute balance. Quantities use at most four decimal places, and manual
movements must change the balance and leave it nonnegative. A concurrent
change returns 409. The balance and movement are persisted together.

### Fixed combos

`GET /api/v1/combos` lists combo products for the authenticated business
in `data.items`. It supports `search`, `categoryId`, `isActive`, `page`,
and `pageSize`. Use the detail endpoint to retrieve the components. The same
pricing rules apply to combos, including the optional `X-Branch-Id` header.

Use `POST /api/v1/combos` with `name`, `price`, optional
`description`, and a nonempty `components` list. Each component has a
`productId` and a positive `quantity` with up to four decimal places.
Components must be distinct, belong to the authenticated business, and
belong outside its reserved `COMBOS` category.

The server assigns the business's reserved `COMBOS` category automatically
and returns `productTypeId: 12` (Product). Registration provisions the
category. For an existing business the first combo creation provisions it
when needed. The sellable product and its components are saved together.
The server uses the Unit typology and preserves the component order
from the request. The response is 201 with `data.product` and
`data.components`, and a Location pointing to `GET /api/v1/combos/{comboId}`.
The GET returns the same shape. Use `data.product.id` as the combo identifier.

`PUT /api/v1/combos/{comboId}` accepts the full combo and an explicit
`isActive` boolean. The submitted components replace the previous
composition and retain the submitted order. Use `isActive: false` to
deactivate the combo or `isActive: true` to reactivate it. The response
is 200 with the updated combo.

### Business contact and branch location

Business and branch contracts identify each record by its UUID.

Initial registration sends the business details, a nonempty `branches`
array, and `administrator` to `POST /api/v1/businesses`. The endpoint creates
the business, its branches and their initial tables, and the administrator
in one transaction. If any branch fails validation, the entire registration
is rolled back. The endpoint returns 201 with `businessId`, `branchId` (the first
branch), `branchIds` in request order, and `administratorId` in `data`.

The server sets the business country to `CO`, currency to `COP`, and time zone
to `America/Bogota`. The business and all its initial branches start active.
Each initial branch inherits the business time zone and uses the default
location of Yopal, Casanare.

Branches start with dine-in, takeaway, and delivery enabled. Packaging
charges start disabled with per-takeaway-unit pricing selected. The
packaging amount and default delivery fee start unset, and delivery fee
overrides are enabled. Each branch in the registration includes its own
`usesTables` and `tableCount`.

Send the complete set of editable fields for each PUT. Both operations
require a JWT with `SUPERADMIN_NEEDED` from the active owner of the business.

| Endpoint | Editable fields |
| --- | --- |
| `PUT /api/v1/businesses/{businessId}` | `name`, `legalName`, `taxIdentification`, `countryCode`, `currencyCode`, `timeZone`, `logoPath`, `email`, `isActive` |
| `PUT /api/v1/branches/{branchId}` | `name`, `address`, `phone`, `operationModeId`, `usesTables`, `departmentId`, `municipalityId`, `timeZone`, `isActive` |

Null clears nullable fields. A null branch time zone inherits the business
time zone, and a null operation mode uses the existing default, `CASH_REGISTER_ONLY`.
`logoPath` stores a reference of up to 500 characters and `email` accepts
up to 254 characters. A municipality requires its active parent department.
Invalid geography returns 422.

The typology catalog supports `groupId` and `parentId` together. Use group
11 for departments and Bogotá D. C., or group 12 with the department's
typology ID as `parentId` for its municipalities. The official DIVIPOLA
codes are returned as strings and retain their leading zeros.

### Branch POS settings

Send `X-Business-Id` to branch endpoints. For `GET /api/v1/branches`, the
owner receives all nondeleted branches of the selected business. For other
users, `X-Branch-Id` is required and filters the list to an active branch
within the selected business. Use `POST /api/v1/branches` to create a branch.
For branch administration, `GET` and `PUT /api/v1/branches/{branchId}` identify
the target record by its route ID. Creating or editing branches requires
`SUPERADMIN_NEEDED`.

`GET /api/v1/pos-settings` (`GetPosSettings`) and
`PUT /api/v1/pos-settings` (`UpdatePosSettings`) use `X-Business-Id` and
`X-Branch-Id` to select an active branch. A nonexistent or inactive scope
returns 404. PUT requires `SETTINGS_ACCESS` and the version returned by GET.
A stale version returns 409.

Both operations return 200 with the following settings in `data`.
`branchId` is returned by the server and supplied in the PUT header.

```json
{
  "dineInEnabled": true,
  "usesTables": false,
  "takeawayEnabled": true,
  "deliveryEnabled": true,
  "packagingChargeEnabled": false,
  "packagingChargeAmount": null,
  "packagingChargeMode": "PER_TAKEAWAY_UNIT",
  "defaultDeliveryFee": null,
  "allowDeliveryFeeOverride": true,
  "version": 1
}
```

`packagingChargeMode` accepts `PER_ORDER` or `PER_TAKEAWAY_UNIT`.
Amounts may be null or nonnegative with up to two decimal places.
The PUT preserves the branch's contact, location, and other operational data.

### Business user administration

These endpoints require a valid JWT with the `USERS_AND_ROLES_MANAGE`
permission claim. `X-Business-Id` is required and `X-Branch-Id` filters
the user records in that business. Creating an account requires both headers
and stores the selected branch as the new user's assignment.

| Method and path | Request | Success |
| --- | --- | --- |
| `GET /api/v1/users` | Optional `X-Branch-Id` header | 200 with active and inactive employees, including administrators |
| `POST /api/v1/users` | `username`, `password`, `firstName`, `lastName`, `email`, `roleId` | 201 with the created user |
| `GET /api/v1/users/{userId}` | | 200 with the selected user |
| `PUT /api/v1/users/{userId}` | `username`, `firstName`, `lastName`, `email`, `roleId` | 200 with `data: true` |
| `PATCH /api/v1/users/{userId}/status` | `isActive` | 200 with `data: true` |

All request body fields shown are required. GET and POST return `id`, `branchId`, `username`,
`firstName`, `lastName`, `email`, `roleId`, `roleCode`, `roleName`, and `isActive`.
Only the active `SUPERADMIN` can create or promote an `ADMINISTRATOR`.
Only the active `SUPERADMIN` can view other administrators in the user list
or by ID, edit them, or change their status. A hidden user returns 404 on
reads and a forbidden edit or status change returns 403.
The user management endpoints protect the owner from editing and status
changes. The owner can edit personal details through the profile endpoints.
A forbidden assignment or owner mutation returns 403.
An inaccessible user returns 404. An invalid role or self-deactivation returns
422. A duplicate username or an operation that would remove the last active
administrator returns 409.

### Roles and permissions

Each endpoint requires a valid JWT. Role operations are scoped to the
authenticated business. Editing role permissions also requires
`USERS_AND_ROLES_MANAGE`.

| Method and path | Request | Success |
| --- | --- | --- |
| `GET /api/v1/permissions` | | 200 with the global catalog |
| `GET /api/v1/roles` | | 200 with the business roles and assigned permissions |
| `PUT /api/v1/roles/{roleId}/permissions` | `permissionIds` | 200 with `data: true` |

Each permission includes `id`, `code`, `name`, and `description`. Each role
includes `id`, `code`, `name`, `isActive`, `usersCount`, and `permissions`.
The count includes active and inactive users in the business and excludes
logically deleted users.
The PUT request replaces the full set of assignments. An empty list clears
the assignments. An inaccessible role returns 404. Unknown or duplicate
permissions, attempts to delegate `SUPERADMIN_NEEDED`, and changes to
`ADMINISTRATOR` or `SUPERADMIN` return 422. Concurrent
edits can return 409.

## 13. Concurrency and Transactional Operations

Critical operations must handle concurrent requests safely.

Examples:

- Opening cash register sessions.
- Closing cash register sessions.
- Charging orders.
- Registering payments.
- Updating inventory.
- Creating orders for occupied restaurant tables.

Use database constraints, transactions, and concurrency
controls when appropriate.

Prevent duplicate commercial operations.

Return HTTP 409 when a request conflicts with the
current resource state.

Do not introduce dedicated idempotency tables or
distributed locking infrastructure without approval.

## 14. API Documentation

Use OpenAPI and Scalar.

Let OpenAPI infer business controller response schemas from action return
types. Keep actions free of recurring documentation attributes such as
`Produces` and `ProducesResponseType`. Document endpoint behavior,
permissions, and relevant error statuses when the action signature does
not convey them.

Interactive API documentation must be available in
development environments.

Production exposure must be explicitly configured.

### OpenAPI operation identifiers

Every new API endpoint must declare an explicit OpenAPI `operationId`.
Use the endpoint method name in PascalCase as a string literal and keep it
unique across the OpenAPI document. For controller actions, use
`[EndpointName("GetBranchById")]`. For an API endpoint mapped directly in
ASP.NET Core, use the equivalent `.WithName("GetBranchById")` metadata.

Keep published identifiers stable through route changes and internal method
renames. Change an existing identifier only for a documented reason. Bruno
collection synchronization tools such as `bruno-openapi-sync` use it to match
the same operation across updates.

## 15. Cancellation and Asynchronous Operations

Use asynchronous methods for database and network operations.

Propagate CancellationToken where appropriate.

Request cancellation must not leave commercial operations
partially persisted.

Use transactions when multiple database changes must
succeed or fail together.

## 16. Health Checks

Expose a basic application health endpoint.

    GET /health

Health checks must not expose sensitive configuration
or infrastructure information.

Database readiness and external integration checks may
be introduced when required.

External provider failures must not incorrectly indicate
that core local POS operations are unavailable.

## 17. General Restrictions

- Do not expose database entities directly.
- Do not return HTTP 200 for errors.
- Do not duplicate business logic across controllers.
- Do not introduce generic CRUD controllers.
- Do not implement speculative endpoints.
- Do not expose sensitive information.
- Do not introduce unnecessary API abstractions.
- Maintain consistency with existing project conventions.
