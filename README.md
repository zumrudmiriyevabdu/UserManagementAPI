# UserManagementAPI

A User Management API built for the HR and IT departments of TechHive Solutions. The API allows creating, retrieving, updating, and deleting user records.

**Technologies:** ASP.NET Core 8 (Minimal API), Postman

## Running the Project

```bash
cd UserManagementAPI
dotnet run
```

The API runs at `http://localhost:5000`.

## Endpoints

| Method | URL | Description | Response |
|---|---|---|---|
| GET | `/users` | List all users | 200 OK |
| GET | `/users/{id}` | Get a single user by ID | 200 OK / 404 Not Found |
| POST | `/users` | Add a new user | 201 Created |
| PUT | `/users/{id}` | Update a user's information | 200 OK / 404 Not Found |
| DELETE | `/users/{id}` | Delete a user | 204 No Content / 404 Not Found |

### Example Request Body (POST and PUT)

```json
{
  "name": "Charlie",
  "email": "charlie@example.com"
}
```

## Testing

I tested all endpoints using Postman.

| Test | Expected | Result |
|---|---|---|
| GET `/users` | 200 OK, list of users | ✅ |
| GET `/users/1` | 200 OK, single user | ✅ |
| GET `/users/99` | 404 Not Found | ✅ |
| POST `/users` | 201 Created, with new ID | ✅ |
| PUT `/users/1` | 200 OK, updated data | ✅ |
| DELETE `/users/2` | 204 No Content | ✅ |

## How Microsoft Copilot Helped

I did the work of building the project, defining the API structure, and running the tests myself. I used Copilot as an assistant to write code faster:

1. **Writing the endpoints.** After creating the ASP.NET Core Web API project, I asked Copilot for code to handle CRUD endpoints with an in-memory list. I reviewed the code it provided and added it to my project's `Program.cs` file.
2. **HTTP status codes.** Copilot helped me choose the appropriate responses for each operation: `404 Not Found` for a missing ID, `201 Created` for a new user, and `204 No Content` for deletion.
3. **Auto-incrementing ID.** I resolved how to assign IDs to new users (max ID + 1) based on Copilot's suggestion.
4. **Test requests.** Using Copilot's example requests, I tested all endpoints in Postman myself and verified the results.

## Notes

- Data is stored in-memory, so it resets when the application restarts.
- Input validation has not been added yet.
