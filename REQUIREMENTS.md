# BookStore POS System - Requirements Document

## Project Overview
A Windows Forms-based Point of Sale (POS) system for a bookstore with offline-first architecture, real-time profit target validation, and role-based access control.

---

## Business Model

### Pricing & Profit Calculation
- **Publisher Cost**: Purchase price from publisher (e.g., MRP with x% discount)
- **Selling Price**: MRP with y% discount applied to customer
- **Profit**: Difference between Publisher Cost and Selling Price
- **Example**: 
  - MRP: ₹100
  - Publisher Discount (x%): 20% = ₹80 (cost to bookstore)
  - Customer Discount (y%): 10% = ₹90 (selling price)
  - Profit: ₹10 per book

### Profit Targets
- **Global Profit Target**: Default for all products (e.g., 10% minimum profit margin)
- **Product-Level Target**: Individual target per book (overrides global if set)
- **Profit Validation Rules**:
  - Salesman: Cannot sell below profit target
  - Manager L1: Can override up to preset limit (e.g., 5% extra discount)
  - Owner: Can set any discount but alerts triggered if below target
  - Admin: Full system maintenance access

---

## User Roles & Permissions

| Role | Permissions |
|------|-------------|
| **Owner** | Full access, discount override (with alerts), profit analysis, user management |
| **Admin** | System maintenance, user management, data sync, backups |
| **Manager L1** | Discount override up to preset limit (5%), sales summary, inventory |
| **Salesman** | Create orders, cannot sell below profit target, view own sales |

---

## Core Features

### 1. Authentication & Authorization
- Login screen with username/password
- Role-based access control (RBAC)
- Session management
- User activity logging

### 2. Order Entry (Book Picking Screen)
- **Display Information**:
  - Book Title, ISBN
  - MRP (recommended selling price)
  - Current Customer Discount (%)
  - Final Selling Price (after discount)
  - Quantity
  - Line Total
  - Order Grand Total
  - **NOT SHOWN**: Purchase price from publisher

- **Validations**:
  - Red border if selling at a loss
  - Warning if profit below target
  - Profit target override options (based on role)

- **Easy Picking**:
  - Barcode scanner support
  - ISBN search
  - Book title search
  - Quick quantity adjustment

### 3. Product Management
- Add/Edit books (MRP, Publisher Cost, Discount %)
- Set individual profit targets
- Manage stock levels
- Upload book catalog (CSV import)

### 4. Inventory Management
- Track stock levels
- Low stock alerts
- Stock adjustments (returns, damage, manual adjustment)
- Reorder points

### 5. Reporting & Analytics
- **Daily Sales Summary**:
  - By Customer
  - By Item
  - Profit analysis (actual vs target)
  
- **Stock Report**:
  - Current stock levels
  - Fast/slow movers
  - Low stock items
  
- **Profit Analysis**:
  - Actual profit vs target
  - Discount given vs target
  - Profit margin by salesman (if multiple)

### 6. Returns & Refunds
- Process book returns
- Refund handling
- Return reason tracking
- Restock quantity

### 7. System Settings
- Global profit target configuration
- Manager L1 override limit (max discount %)
- Tax settings (if applicable)
- Receipt formatting
- System backup & restore

---

## Technical Stack

### Frontend
- **Framework**: Windows Forms (.NET Framework/Core)
- **Language**: C#
- **UI Pattern**: MVVM/MVP for maintainability

### Backend & Data
- **Local Storage**: SQLite (for offline operation)
- **Cloud Storage**: Supabase (PostgreSQL backend)
- **Sync Strategy**: Offline-first with eventual consistency
- **Authentication**: Supabase Auth (initially email/password)

### Libraries & Tools
- `Supabase.csharp` - Supabase client
- `System.Data.SQLite` - SQLite integration
- `Newtonsoft.Json` - JSON serialization
- `NLog` - Logging
- `EntityFramework` or `Dapper` - ORM (decision pending)
- `BarcodeLib` - Barcode support

---

## Database Schema

### SQLite (Local) & Supabase (Cloud) Tables

#### 1. Users
```
id (PK), username (UNIQUE), email, role, password_hash, 
is_active, created_at, updated_at, last_login
```

#### 2. Products
```
id (PK), isbn (UNIQUE), title, author, mrp, publisher_cost,
default_discount_percent, profit_target, stock_level, 
reorder_point, is_active, created_at, updated_at
```

#### 3. Orders (Sales)
```
id (PK), order_number (UNIQUE), user_id (FK), customer_name, 
customer_phone, order_date, total_amount, profit_amount, 
discount_given_percent, notes, sync_status, created_at, updated_at
```

#### 4. OrderItems
```
id (PK), order_id (FK), product_id (FK), quantity, mrp, 
selling_price, discount_percent, line_total, profit_line, 
is_loss_sale, created_at
```

#### 5. ProfitTargets
```
id (PK), product_id (FK), target_profit_percent, 
global_override (boolean), created_at, updated_at
```

#### 6. Inventory Adjustments
```
id (PK), product_id (FK), quantity_change, reason 
(sale, return, damage, manual), reference_id, created_at
```

#### 7. SyncLog
```
id (PK), table_name, record_id, action (INSERT/UPDATE/DELETE), 
sync_status (pending, synced, failed), last_attempt, 
retry_count, created_at
```

#### 8. AuditLog
```
id (PK), user_id (FK), action, table_name, record_id, 
old_value, new_value, created_at
```

---

## Offline-First Sync Strategy

### Local Changes (SQLite)
1. All transactions recorded locally in SQLite
2. Each transaction marked with `sync_status = 'pending'`
3. Order stored in `SyncLog` for tracking

### Sync to Cloud (Supabase)
1. When internet is available, sync service triggered
2. Process pending records in batches
3. Update `sync_status` to 'synced' on success
4. Retry failed syncs (exponential backoff)
5. Log all sync attempts for audit trail

### Conflict Resolution
- Last-write-wins (LWW) for single-user mode
- Timestamp-based conflict detection
- User notification if conflicts occur

---

## MVP Scope (Phase 1)

✅ **Included**:
- User authentication & role-based access
- Order entry with profit validation
- Basic inventory tracking
- Local SQLite storage
- Offline-first sync to Supabase
- Daily sales & stock reports
- Receipt generation (simple text)
- System settings for profit targets
- Audit logging
- Barcode scanner support (prepared)

❌ **Excluded (Phase 2)**:
- Advanced analytics/dashboards
- Multiple payment methods
- Customer loyalty program
- Vendor management
- Advanced reporting (BI tools)
- Multi-location support
- Mobile app
- E-commerce integration

---

## Git Repository Structure

```
BookStoreApp/
├── BookStoreApp.sln                 # Visual Studio solution
├── REQUIREMENTS.md                  # This file
├── README.md                        # Setup instructions
├── .gitignore                       # C# .gitignore
├── docs/                            # Documentation
│   ├── database-schema.sql
│   ├── api-design.md
│   └── user-guide.md
├── src/
│   ├── BookStoreApp.UI/             # WinForms UI project
│   │   ├── Forms/
│   │   │   ├── LoginForm.cs
│   │   │   ├── OrderEntryForm.cs
│   │   │   ├── ProductManagementForm.cs
│   │   │   ├── ReportsForm.cs
│   │   │   └── SettingsForm.cs
│   │   ├── Components/              # Reusable controls
│   │   ├── Resources/               # Images, icons
│   │   └── Program.cs
│   │
│   ├── BookStoreApp.Business/       # Business logic
│   │   ├── Services/
│   │   │   ├── OrderService.cs
│   │   │   ├── ProductService.cs
│   │   │   ├── ProfitCalculationService.cs
│   │   │   ├── SyncService.cs
│   │   │   └── AuthenticationService.cs
│   │   ├── Models/
│   │   └── Validators/
│   │
│   ├── BookStoreApp.Data/           # Data access layer
│   │   ├── Repositories/
│   │   │   ├── IRepository.cs
│   │   │   ├── ProductRepository.cs
│   │   │   ├── OrderRepository.cs
│   │   │   └── UserRepository.cs
│   │   ├── Context/
│   │   │   ├── LocalDbContext.cs    # SQLite
│   │   │   └── RemoteDbContext.cs   # Supabase
│   │   ├── Migrations/              # DB schema updates
│   │   └── SyncEngine/
│   │
│   └── BookStoreApp.Models/         # Shared models
│       ├── User.cs
│       ├── Product.cs
│       ├── Order.cs
│       ├── OrderItem.cs
│       └── SyncLog.cs
│
├── tests/                           # Unit & integration tests
│   ├── BookStoreApp.Business.Tests/
│   └── BookStoreApp.Data.Tests/
│
├── config/
│   ├── app-settings.json            # App configuration
│   └── database-schema.sql          # Initial schema
│
└── scripts/
    ├── init-database.ps1            # Database initialization
    └── setup.md                     # Setup guide
```

---

## GitHub Setup Instructions

1. **Create Repository on GitHub**
   ```bash
   # Go to https://github.com/new
   # Create "BookStoreApp" repository (private recommended)
   # Choose: No template, Add .gitignore (C#), MIT License
   ```

2. **Local Git Configuration**
   ```bash
   cd c:\Users\MahfuzulHoque\source\repos\BookStoreApp
   git init
   git remote add origin https://github.com/YOUR_USERNAME/BookStoreApp.git
   git add .
   git commit -m "Initial commit: Project setup and requirements"
   git branch -M main
   git push -u origin main
   ```

3. **Branching Strategy**
   - `main` - Production-ready code
   - `develop` - Integration branch
   - `feature/*` - Feature branches
   - `bugfix/*` - Bug fix branches

---

## Development Phases

### Phase 1 (MVP - Current)
- Login & RBAC
- Order entry with profit validation
- Basic inventory
- Offline-first sync
- Daily reports
- System settings

### Phase 2 (Enhancement)
- Advanced reporting/dashboards
- Customer database
- Batch import/export
- Receipt customization
- Multi-location prep

### Phase 3 (Scale)
- Multiple payment methods
- E-commerce integration
- Business analytics
- Mobile app

---

## Success Criteria for MVP Demo
- ✅ User can login with appropriate role
- ✅ User can create an order with barcode/ISBN search
- ✅ System prevents selling below profit target
- ✅ Owner receives alerts for below-target discounts
- ✅ Red border appears on loss-making sales
- ✅ Daily sales summary report works
- ✅ Stock tracking updates after each sale
- ✅ Offline mode works without internet
- ✅ Data syncs to cloud when internet returns
- ✅ System logs all user actions for audit

---

## Notes
- All timestamps in UTC
- Profit calculations rounded to 2 decimal places
- Password hashing using bcrypt
- Session timeout: 30 minutes of inactivity
- Backup strategy: Daily automated backups to cloud
