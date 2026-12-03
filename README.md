# UserManagementAPI

A User Management API built for TechHive Solutions' HR and IT departments. The API allows creating, retrieving, updating and deleting user records.

**Technologies:** ASP.NET Core 8 (Minimal API), Postman

## Running the project

```bash
cd UserManagementAPI
dotnet run
```

The API runs at `http://localhost:5000`.

## Endpoints

| Method | URL | Description | Response |
|---|---|---|---|
| GET | `/users` | Get all users | 200 OK |
| GET | `/users/{id}` | Get a user by ID | 200 OK / 404 Not Found |
| POST | `/users` | Add a new user | 201 Created / 400 Bad Request |
| PUT | `/users/{id}` | Update a user | 200 OK / 400 / 404 |
| DELETE | `/users/{id}` | Delete a user | 204 No Content / 404 Not Found |

### Sample request (POST and PUT)

```json
{
  "name": "Charlie",
  "email": "charlie@example.com"
}
```

---

## Activity 1: Building the API

I set up the project, defined the API structure and ran the tests myself. I used Copilot as an assistant to write the code faster:

1. **Writing the endpoints.** After creating the ASP.NET Core Web API project, I asked Copilot for CRUD endpoint code using an in-memory list. I reviewed the code it suggested and added it to my project's `Program.cs`.
2. **HTTP status codes.** Copilot helped choose the right response for each operation: `404 Not Found` for a missing ID, `201 Created` for a new user, and `204 No Content` for deletion.
3. **Automatic IDs.** I handled ID assignment for new users (highest existing ID + 1) based on Copilot's suggestion.
4. **Test requests.** I used Copilot's sample requests to test all endpoints and verify the results.

---

## Activity 2: Debugging and Fixing Issues

After the first version of the API, TechHive Solutions reported several issues: users were being added without validation, requests for non-existent users caused errors, and the API could crash due to unhandled exceptions.

### Issues found by Copilot

I gave the code to Copilot and asked it to find bugs, missing validation and error handling problems. Copilot identified the following:

1. **No name validation.** Users could be created with an empty (`""`) or whitespace-only (`"   "`) name.
2. **No email validation.** Invalid emails such as `"abc"` or `"test"` were accepted.
3. **Duplicate emails.** Multiple users could be created with the same email.
4. **Duplicate emails on update.** A PUT request could change a user's email to another user's email.
5. **No null request check.** An empty or malformed request body could cause unexpected behavior.
6. **No exception handling.** Unexpected errors returned a 500 response without a meaningful message.
7. **Inefficient lookups.** Every endpoint used `FirstOrDefault()`, which scans the whole list (O(n)).

### Fixes applied

| Issue | Fix |
|---|---|
| Empty name | `string.IsNullOrWhiteSpace` check, returns `400 Bad Request` |
| Invalid email | Added an `IsValidEmail()` helper based on `MailAddress` |
| Duplicate email | Email uniqueness is checked on POST and PUT (case-insensitive) |
| Null request | Returns `400 Bad Request` for a null body |
| Unhandled exceptions | Added `try-catch` to all endpoints, returning `Results.Problem()` on error |
| Slow lookups | Replaced `List<User>` with `Dictionary<int, User>`; `TryGetValue()` and `Remove()` make lookups O(1) |

**Note:** the project does not use a database yet; data is stored in memory. The "failed database queries" issue is addressed by the `try-catch` blocks, which will also catch database errors once a database is connected.

### Test results

**Main cases:**

| Test | Expected | Result |
|---|---|---|
| GET `/users` | 200, list of users | ✅ |
| GET `/users/1` | 200, single user | ✅ |
| GET `/users/99` | 404 | ✅ |
| POST with valid data | 201, new user (id: 3) | ✅ |
| PUT `/users/1` with valid data | 200, updated user | ✅ |
| DELETE `/users/2` | 204 | ✅ |

**Validation and edge cases:**

| Test | Expected | Result |
|---|---|---|
| POST with empty name | 400 "Name cannot be empty." | ✅ |
| POST with invalid email (`notanemail`) | 400 "Invalid email address." | ✅ |
| POST with existing email | 400 "Email already exists." | ✅ |
| PUT with another user's email | 400 "Email already exists." | ✅ |
| PUT with non-existent ID | 404 | ✅ |
| DELETE with non-existent ID | 404 | ✅ |

### How Copilot helped with debugging

- **Found issues quickly.** Instead of reviewing the code line by line, Copilot listed 7 issues at once.
- **Gave an example for each issue.** Copilot showed which inputs caused problems (`""`, `"abc"`). I then used these examples as test cases.
- **Suggested fixes as code.** Copilot proposed the validation, `try-catch` and `Dictionary` changes together. I reviewed and applied them.
- **Explained the performance improvement.** Copilot explained that a `List` lookup is O(n) while a `Dictionary` lookup is O(1).
- **Recommended next steps.** For production use, Copilot recommended Data Annotations, FluentValidation, and a global exception handling middleware instead of repeating `try-catch` in every endpoint. I plan to apply this in the next stage.

---

## Activity 3: Middleware

To meet TechHive Solutions' corporate policies, the API needed request/response logging for auditing, standardized error handling across all endpoints, and token-based authentication. I used Copilot to create three custom middleware components and configure the pipeline.

### Middleware components

**1. ErrorHandlingMiddleware**
- Wraps the rest of the pipeline in a `try-catch` block.
- Catches any unhandled exception and returns `500` with a consistent JSON body:
  ```json
  { "error": "Internal server error." }
  ```
- Because errors are now handled centrally, I removed the repeated `try-catch` blocks from every endpoint that were added in Activity 2. This follows Copilot's earlier recommendation.

**2. AuthenticationMiddleware**
- Reads the `Authorization` header from each request.
- Accepts only requests with a valid Bearer token (`Authorization: Bearer my-secret-token`).
- Returns `401 Unauthorized` if the header is missing or the token is invalid.

**3. LoggingMiddleware**
- Uses `ILogger` to log the HTTP method, request path and response status code for every request that reaches the endpoints.
- Example log output:
  ```
  HTTP GET /users => 200
  ```

### Pipeline configuration

The middleware is registered in `Program.cs` in this order:

```csharp
app.UseMiddleware<ErrorHandlingMiddleware>();   // 1. catches errors from everything after it
app.UseMiddleware<AuthenticationMiddleware>();  // 2. blocks unauthorized requests early
app.UseMiddleware<LoggingMiddleware>();         // 3. logs authorized requests and their responses
```

- **Error handling comes first** so it can catch exceptions thrown anywhere later in the pipeline.
- **Authentication comes second** so invalid requests are rejected before any further work is done, which improves both security and performance.
- **Logging comes last** so it records the final status code returned by the endpoints.

A test endpoint, `GET /test-error`, was added to throw an exception and verify the error handling middleware.

### Test results

| Test | Expected | Result |
|---|---|---|
| GET `/users` without a token | 401 Unauthorized | ✅ |
| GET `/users` with a wrong token | 401 Unauthorized | ✅ |
| GET `/users` with a valid token | 200, list of users | ✅ |
| GET `/test-error` with a valid token | 500, `{"error":"Internal server error."}` | ✅ |
| Terminal logs | `HTTP GET /users => 200` | ✅ |

### How Copilot helped

- **Generated all three middleware classes** from a single prompt describing the requirements.
- **Configured the pipeline in the required order** and explained why each middleware is placed where it is.
- **Added a test endpoint** (`/test-error`) so the error handling could be verified easily.
- **Provided example requests** for authorized, unauthorized and error cases, which I used as test cases.
- **Simplified the code.** Centralized error handling replaced the duplicated `try-catch` blocks in each endpoint.

### Known limitations

- The token is a hard-coded value for demonstration. In production it should be replaced with JWT authentication and stored securely (for example in configuration or a secrets store).
- Because of the required order, requests rejected by authentication (401) are not logged. For full auditing, the logging middleware could be moved before authentication.

## Next steps

- JWT-based authentication
- Database integration
