# BookStore POS System

A Windows Forms-based Point of Sale system for bookstores with offline-first architecture, role-based access control, and real-time profit tracking.

## Quick Start

### Prerequisites
- Windows 10/11
- .NET Framework 4.7.2+ or .NET 6+
- Visual Studio 2019+ (Community Edition is free)
- Git

### Setup Instructions

1. **Clone the Repository**
   ```bash
   git clone https://github.com/YOUR_USERNAME/BookStoreApp.git
   cd BookStoreApp
   ```

2. **Open Visual Studio**
   - Open `BookStoreApp.sln`
   - Right-click Solution → Restore NuGet Packages

3. **Initialize Database**
   ```bash
   # Run PowerShell script to create SQLite database
   ./scripts/init-database.ps1
   ```

4. **Configure Settings**
   - Copy `config/app-settings.example.json` to `config/app-settings.json`
   - Add your Supabase URL and API key
   - Set default profit target percentage

5. **Run Application**
   - Set `BookStoreApp.UI` as startup project
   - Press F5 or Debug → Start Debugging

### Default Login Credentials (Development Only)
```
Username: admin
Password: Admin@123
Role: Admin
```

**⚠️ Change these immediately after first login!**

## Architecture

```
BookStoreApp/
├── UI Layer (WinForms)
├── Business Logic Layer (Services)
├── Data Access Layer (Repositories)
└── Database Layer (SQLite + Supabase)
```

## Key Features

✅ **Authentication & Authorization**
- Role-based access control (Owner, Admin, Manager L1, Salesman)
- Session management
- Audit logging

✅ **Order Management**
- Quick product search (ISBN, barcode, title)
- Real-time profit calculation
- Profit target validation
- Loss sale detection with UI alerts

✅ **Inventory Tracking**
- Stock level management
- Low stock alerts
- Inventory adjustments (returns, damage)

✅ **Reporting**
- Daily sales summary (by customer, by item)
- Stock reports
- Profit analysis

✅ **Offline-First Sync**
- Works without internet
- Auto-syncs to Supabase when online
- Conflict resolution

## Development Workflow

### Creating a Feature Branch
```bash
git checkout develop
git pull origin develop
git checkout -b feature/your-feature-name
```

### Making Commits
```bash
git add .
git commit -m "feat: your descriptive message"
git push origin feature/your-feature-name
```

### Creating a Pull Request
- Go to GitHub and create PR from your branch to `develop`
- Request code review
- After approval, merge to `develop`
- After testing, merge `develop` to `main` for release

## Configuration Files

- `app-settings.json` - App configuration
- `database-schema.sql` - Initial database schema
- `REQUIREMENTS.md` - Detailed business requirements

## Troubleshooting

### SQLite Database Locked
```bash
# Delete and recreate database
del local.db
./scripts/init-database.ps1
```

### NuGet Package Issues
```bash
# Clear NuGet cache and restore
nuget locals all -clear
# In Visual Studio: Tools → NuGet Package Manager → Package Manager Settings
```

### Sync Issues
- Check `SyncLog` table for failed syncs
- Verify internet connection
- Check Supabase API key in settings

## Support & Contact
For issues or questions, please open an issue on GitHub.

---

**Version**: 1.0.0-MVP  
**Last Updated**: December 2024  
**License**: MIT
