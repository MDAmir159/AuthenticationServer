# Quick Setup Guide

## Prerequisites
1. **Docker Desktop** - Download and install from [docker.com](https://www.docker.com/products/docker-desktop/)
2. **.NET 9 SDK** - Download from [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/9.0)
3. **Git** - For version control

## Quick Start

### Option 1: Docker Compose (Recommended)

1. **Start Docker Desktop**
2. **Clone and setup**:
   ```bash
   cd AuthenticationServer
   cp .env.example .env
   # Edit .env file with your configuration
   ```

3. **Run with Docker Compose**:
   ```bash
   # Development environment
   docker-compose up -d

   # Production environment
   docker-compose -f docker-compose.yml -f docker-compose.prod.yml up -d
   ```

4. **Access services**:
   - API: http://localhost:5000
   - Swagger: http://localhost:5000/swagger
   - pgAdmin: http://localhost:5050 (admin@admin.com / admin123)

### Option 2: Local Development

1. **Setup Database** (PostgreSQL required):
   ```bash
   # Update connection string in appsettings.Development.json
   ```

2. **Run migrations**:
   ```bash
   cd src/AuthenticationServer.Api
   dotnet ef database update
   ```

3. **Run application**:
   ```bash
   dotnet run
   ```

## Default Test Accounts

After seeding, these accounts are available:

**Admin User:**
- Email: admin@authserver.com
- Password: Admin@123
- Roles: Admin, User

**Regular User:**
- Email: user@authserver.com  
- Password: User@123
- Role: User

## API Endpoints

### Authentication
- `POST /api/auth/register` - Register new user
- `POST /api/auth/login` - Login user
- `POST /api/auth/logout` - Logout user
- `POST /api/auth/refresh-token` - Refresh JWT token
- `POST /api/auth/forgot-password` - Request password reset
- `POST /api/auth/reset-password` - Reset password

### Users
- `GET /api/users` - Get all users (Admin only)
- `GET /api/users/{id}` - Get user by ID
- `PUT /api/users/{id}` - Update user
- `DELETE /api/users/{id}` - Soft delete user (Admin only)

### Roles
- `GET /api/roles` - Get all roles
- `POST /api/roles` - Create role (Admin only)
- `PUT /api/roles/{id}` - Update role (Admin only)
- `DELETE /api/roles/{id}` - Delete role (Admin only)

### Health Checks
- `GET /health` - Basic health check
- `GET /health/detailed` - Detailed health information

## Troubleshooting

### Docker Issues
1. **Docker not running**: Start Docker Desktop
2. **Port conflicts**: Change ports in docker-compose.yml
3. **Permission issues**: Run as administrator/sudo

### Database Issues  
1. **Connection failed**: Check PostgreSQL is running
2. **Migration errors**: Run `dotnet ef database drop` then `dotnet ef database update`

### Authentication Issues
1. **JWT errors**: Check JWT configuration in appsettings.json
2. **Login fails**: Verify user exists and password is correct
3. **Authorization fails**: Check user roles and permissions

## Production Deployment

1. **Update .env file** with production values
2. **Use production compose**:
   ```bash
   docker-compose -f docker-compose.yml -f docker-compose.prod.yml up -d
   ```
3. **Configure reverse proxy** (Nginx included)
4. **Set up monitoring** and logging
5. **Configure backup** for PostgreSQL database

## Environment Variables

Key variables to configure:
- `ASPNETCORE_ENVIRONMENT`: Development/Production
- `ConnectionStrings__DefaultConnection`: Database connection
- `Jwt__Key`: JWT signing key (32+ characters)
- `Email__*`: SMTP configuration for email features

For complete list, see `.env.example` file.