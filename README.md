# Employee Management System API

A modern, secure REST API for employee management built with .NET 10.0, PostgreSQL, and Firebase Authentication.

## Features

- 🔐 **Firebase Authentication** - Secure authentication with session-based cookies
- 👥 **Employee Management** - Complete CRUD operations for employees
- 👨‍👩‍👧‍👦 **Family Information** - Manage spouse and children data for employees
- 🖼️ **Image Upload** - Firebase Storage integration for employee photos
- 📊 **Pagination & Search** - Efficient data retrieval with filtering
- 🔒 **Role-Based Access Control** - Admin and user role management
- 🌐 **CORS Support** - Configured for frontend integration
- ⚡ **Auto Migrations** - Database migrations run automatically on startup

## Tech Stack

- **.NET 10.0** - Modern C# with minimal API architecture
- **PostgreSQL** - Robust relational database
- **Entity Framework Core** - ORM for database operations
- **Firebase Admin SDK** - Authentication and file storage
- **Modular Architecture** - Clean, maintainable code structure

## Project Structure

```
dotnet-server/
├── Core/                          # Core functionality
│   ├── Extensions/                # Service extensions
│   ├── Middleware/                # Custom middleware
│   └── Services/                  # Core services
├── Data/                          # Data layer
│   ├── Entities/                  # Database entities
│   └── Repositories/              # Repository pattern
├── Modules/                       # Feature modules
│   ├── Auth/                      # Authentication module
│   ├── Employee/                  # Employee module
│   ├── Dashboard/                 # Dashboard module
│   └── Common/                    # Shared interfaces & models
├── Migrations/                    # EF Core migrations
├── Config/                        # Configuration files
│   └── firebase-service-account.json
└── Program.cs                     # Application entry point
```

## Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL 13+
- Firebase Project (for authentication and storage)

## Environment Setup

Create a `.env` file in the root directory:

```env
# Database
DATABASE_URL=Host=localhost;Database=employee_db;Username=postgres;Password=yourpassword

# Firebase Configuration
FIREBASE_API_KEY=your_firebase_api_key
FIREBASE_AUTH_DOMAIN=your-project.firebaseapp.com
FIREBASE_PROJECT_ID=your-project-id
FIREBASE_STORAGE_BUCKET=your-project.appspot.com
FIREBASE_MESSAGING_SENDER_ID=your_sender_id
FIREBASE_APP_ID=your_app_id
```

Place your Firebase service account JSON file at `Config/firebase-service-account.json`.

## Installation

1. **Clone the repository**
   ```bash
   git clone https://github.com/riyad899/backend-dotnet.git
   cd backend-dotnet
   ```

2. **Restore dependencies**
   ```bash
   dotnet restore
   ```

3. **Setup environment variables**
   - Copy `.env.example` to `.env`
   - Update with your configuration

4. **Run database migrations** (automatic on startup)
   ```bash
   dotnet ef database update
   ```

5. **Run the application**
   ```bash
   dotnet run
   ```

The API will start at `http://localhost:5000` (or configured port).

## API Endpoints

### Authentication

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| POST | `/api/auth/register` | Register new user | No |
| POST | `/api/auth/login` | Login user | No |
| POST | `/api/auth/logout` | Logout user | No |
| GET | `/api/auth/me` | Get current user | Yes |
| GET | `/api/auth/verify` | Verify session token | No |

### Employees

| Method | Endpoint | Description | Auth Required | Role |
|--------|----------|-------------|---------------|------|
| GET | `/api/employees` | Get all employees (paginated) | No | - |
| GET | `/api/employees/{id}` | Get employee by ID | No | - |
| POST | `/api/employees` | Create new employee | Yes | Admin |
| PUT | `/api/employees/{id}` | Update employee | Yes | Admin |
| DELETE | `/api/employees/{id}` | Delete employee | Yes | Admin |
| POST | `/api/employees/upload-image` | Upload employee image | Yes | Admin |

### Spouse Management

| Method | Endpoint | Description | Auth Required | Role |
|--------|----------|-------------|---------------|------|
| POST | `/api/employees/{employeeId}/spouse` | Add spouse | Yes | Admin |
| PUT | `/api/employees/{employeeId}/spouse` | Update spouse | Yes | Admin |
| DELETE | `/api/employees/{employeeId}/spouse` | Delete spouse | Yes | Admin |

### Children Management

| Method | Endpoint | Description | Auth Required | Role |
|--------|----------|-------------|---------------|------|
| POST | `/api/employees/{employeeId}/children` | Add child | Yes | Admin |
| PUT | `/api/employees/{employeeId}/children/{childId}` | Update child | Yes | Admin |
| DELETE | `/api/employees/{employeeId}/children/{childId}` | Delete child | Yes | Admin |

## Request & Response Examples

### Register User

**Request:**
```json
POST /api/auth/register
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "SecurePass123!",
  "displayName": "John Doe"
}
```

**Response:**
```json
{
  "success": true,
  "message": "Registration successful",
  "data": {
    "email": "user@example.com",
    "userId": "firebase_uid",
    "idToken": "jwt_token",
    "expiresIn": "3600",
    "dbUserId": 1
  }
}
```

### Create Employee

**Request:**
```json
POST /api/employees
Content-Type: application/json

{
  "name": "Jane Smith",
  "nid": "1234567890",
  "email": "jane.smith@company.com",
  "phone": "+8801712345678",
  "department": "IT",
  "position": "Software Engineer",
  "dateOfBirth": "1990-05-15",
  "joiningDate": "2023-01-10",
  "salary": 75000,
  "address": "123 Main St, Dhaka"
}
```

**Response:**
```json
{
  "success": true,
  "message": "Employee created successfully",
  "data": {
    "id": 1
  }
}
```

### Get Employees (Paginated)

**Request:**
```
GET /api/employees?page=1&pageSize=10&search=john
```

**Response:**
```json
{
  "success": true,
  "message": "Employees retrieved successfully",
  "data": {
    "data": [
      {
        "id": 1,
        "name": "John Smith",
        "nid": "1234567890",
        "email": "john.smith@company.com",
        "phone": "+8801712345678",
        "department": "IT",
        "position": "Senior Developer",
        "dateOfBirth": "1990-05-15",
        "joiningDate": "2020-01-10",
        "salary": 75000,
        "address": "Dhaka, Gulshan-2",
        "imageUrl": "https://storage.example.com/image.jpg",
        "spouse": {
          "id": 1,
          "name": "Jane Smith",
          "nid": "9876543210",
          "dateOfBirth": "1992-03-20",
          "phone": "+8801787654321",
          "occupation": "Teacher"
        },
        "children": [
          {
            "id": 1,
            "name": "Tom Smith",
            "dateOfBirth": "2015-08-10",
            "gender": "Male",
            "education": "Primary School"
          }
        ]
      }
    ],
    "total": 50,
    "page": 1,
    "pageSize": 10,
    "totalPages": 5
  }
}
```

## Authentication

The API uses session-based authentication with Firebase:

1. **Register/Login**: Call the auth endpoints to get a session cookie
2. **Session Cookie**: Automatically set as HTTP-only cookie
3. **Protected Routes**: Include the session cookie in subsequent requests
4. **Logout**: Clear the session by calling the logout endpoint

### Session Cookie Details
- Name: `session`
- Duration: 5 days
- Attributes: HttpOnly, Secure (in production), SameSite=Lax

## Database Schema

### Users Table
- `id` (Primary Key)
- `firebase_uid` (Unique)
- `email` (Unique)
- `display_name`
- `role` (user/admin)
- `email_verified`
- `created_at`, `updated_at`, `last_login`

### Employees Table
- `id` (Primary Key)
- `name`, `nid` (Unique)
- `email`, `phone`
- `department`, `position`
- `date_of_birth`, `joining_date`
- `salary`, `address`
- `image_url`
- `created_at`, `updated_at`, `created_by`

### Spouses Table
- `id` (Primary Key)
- `employee_id` (Foreign Key)
- `name`, `nid`
- `date_of_birth`, `phone`, `occupation`
- `created_at`, `updated_at`

### Children Table
- `id` (Primary Key)
- `employee_id` (Foreign Key)
- `name`, `date_of_birth`
- `gender`, `education`
- `created_at`, `updated_at`

## Error Handling

The API uses consistent error responses:

```json
{
  "success": false,
  "message": "Error description",
  "data": {
    "error": "Detailed error message"
  }
}
```

Common HTTP status codes:
- `200` - Success
- `400` - Bad Request
- `401` - Unauthorized
- `403` - Forbidden
- `404` - Not Found
- `500` - Internal Server Error

## Development

### Run in Development Mode
```bash
dotnet run --environment Development
```

### Create New Migration
```bash
dotnet ef migrations add MigrationName
```

### Update Database
```bash
dotnet ef database update
```

### Build for Production
```bash
dotnet publish -c Release -o ./publish
```

## CORS Configuration

The API allows requests from:
- `http://localhost:5173`
- `http://localhost:5174`
- `http://localhost:3000`

Update `Program.cs` to add more origins:
```csharp
policy.WithOrigins("http://localhost:5173", "https://yourdomain.com")
```

## Security Features

- ✅ Firebase Authentication with secure session cookies
- ✅ Role-based access control (Admin/User)
- ✅ Password-based authentication
- ✅ HTTPS ready (enable in production)
- ✅ Global error handling middleware
- ✅ Input validation on all endpoints
- ✅ SQL injection prevention via EF Core

## Sample Data

The application seeds 10 sample employees on first run:
- Various departments (IT, HR, Finance, Marketing, Operations)
- Different positions and salary ranges
- Complete employee information

## License

This project is licensed under the MIT License.

## Contact

For questions or support, please contact:
- GitHub: [@riyad899](https://github.com/riyad899)
- Repository: [backend-dotnet](https://github.com/riyad899/backend-dotnet)

---

Built with ❤️ using .NET and PostgreSQL
