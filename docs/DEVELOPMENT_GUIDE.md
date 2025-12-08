# BookStore POS - Development Guide

## Project Status: MVP Phase 1

### Completed ✅
- [x] Project structure and layering
- [x] Database schema (SQLite & Supabase templates)
- [x] Core domain models
- [x] Authentication service with role-based access control
- [x] Profit calculation engine with discount validation
- [x] Order and Product repositories
- [x] Login form (basic UI)
- [x] Git repository initialization

### In Progress 🔄
- [ ] Order entry/picking screen (main feature)
- [ ] Reporting module (sales summary, stock, profit analysis)
- [ ] Sync service for offline-first architecture

### Todo 📋
- [ ] Product management screen
- [ ] Invoice/receipt generation
- [ ] System settings screen
- [ ] User management screen
- [ ] Audit logging interface
- [ ] Error handling and validation
- [ ] Unit tests
- [ ] Supabase integration
- [ ] Final testing and client demo

---

## Architecture Overview

### Layers
```
┌─────────────────────────────────┐
│   BookStoreApp.UI (WinForms)   │  ← User Interface
├─────────────────────────────────┤
│  BookStoreApp.Business          │  ← Business Logic & Services
├─────────────────────────────────┤
│  BookStoreApp.Data              │  ← Data Access & Repositories
├─────────────────────────────────┤
│  BookStoreApp.Models            │  ← Domain Models & Enums
├─────────────────────────────────┤
│  Database (SQLite + Supabase)   │  ← Persistence
└─────────────────────────────────┘
```

### Key Services
1. **AuthenticationService** - User login, role validation, session management
2. **ProfitCalculationService** - Profit margin calculations, discount validation
3. **OrderService** - Order creation, inventory updates, profit checks
4. **SyncService** (TODO) - Offline-first sync to Supabase

### Data Flow for Order Creation
```
OrderEntryForm
    ↓
OrderService.CreateOrder()
    ↓
ProfitCalculationService.ValidateDiscount()
    ↓
AuthenticationService.HasPermission()
    ↓
OrderRepository.Create()
    ↓
ProductRepository.Update() [Stock]
    ↓
Local SQLite DB
    ↓
SyncService (when online) → Supabase
```

---

## Next Steps for MVP Completion

### 1. Order Entry Screen (HIGH PRIORITY)
**File**: `src/BookStoreApp.UI/Forms/OrderEntryForm.cs`

Features needed:
- ISBN/Barcode input with autocomplete
- Book details display (title, author, MRP)
- Quantity input
- Discount percentage input with live profit calculation
- Red border on loss sales
- Yellow warning on below-target profits
- Line item list with total
- Create order button

Design considerations:
- Fast, intuitive for salesmen to pick orders quickly
- Clear profit alerts (especially red for Owner/Admin roles)
- Show selling price (not cost price)
- Number pad for quantity (tablet-friendly)

### 2. Reporting Module (MEDIUM PRIORITY)
**File**: `src/BookStoreApp.Business/Services/ReportingService.cs`

Reports needed:
1. **Daily Sales Summary**
   - By Customer: Name, # items, total amount, profit
   - By Item: Title, qty sold, revenue, profit

2. **Stock Report**
   - Current stock levels
   - Fast/slow movers
   - Low stock warnings

3. **Profit Analysis**
   - Actual vs target profit
   - Discount patterns
   - Loss sales (if any)

### 3. Sync Service (MEDIUM PRIORITY)
**File**: `src/BookStoreApp.Business/Services/SyncService.cs`

Features:
- Detect internet connectivity
- Queue pending orders for sync
- Batch sync to Supabase
- Retry failed syncs with exponential backoff
- Conflict resolution (last-write-wins for MVP)
- User notifications on sync status

### 4. Product Management (LOW PRIORITY - Can demo with sample data)
**File**: `src/BookStoreApp.UI/Forms/ProductManagementForm.cs`

Features:
- Add/edit products
- Set pricing (MRP, cost, discount %)
- Set individual profit targets
- CSV import for bulk upload
- Stock adjustments

---

## Database Notes

### Local Database (SQLite)
- Path: `./local.db`
- Auto-created on first run
- Contains all tables for offline operation
- `SyncLog` table tracks what needs syncing

### Cloud Database (Supabase)
- PostgreSQL backend
- Schema mirrors SQLite
- Authentication via Supabase Auth
- Real-time sync for multi-user scenarios (future)

### Sync Status Values
- `1 = Pending` - Not yet synced
- `2 = Synced` - Successfully sent to cloud
- `3 = Failed` - Sync attempt failed, will retry

---

## Testing the MVP

### Manual Testing Checklist
- [ ] Login with admin credentials
- [ ] Create order with valid discount
- [ ] Create order with discount below target (check warning)
- [ ] Try to create order with loss sale (should fail for salesman)
- [ ] Check daily sales summary
- [ ] Check stock levels updated
- [ ] Create a few orders
- [ ] Close and reopen app (verify local persistence)

### Test Data to Create
1. Add sample books with ISBNs
2. Create 3-5 test orders
3. Try discounts at different levels
4. Verify profit calculations

---

## Code Patterns & Conventions

### Naming Conventions
- Classes: PascalCase
- Methods: PascalCase
- Properties: PascalCase
- Private fields: _camelCase
- Local variables: camelCase

### Repository Pattern
All data access through repositories:
```csharp
var product = _productRepository.GetById(id);
product.StockLevel -= quantity;
_productRepository.Update(product);
```

### Service Pattern
Business logic in services:
```csharp
var result = _orderService.CreateOrder(name, phone, items);
if (result.Success)
{
    // Handle success
}
```

### Error Handling
- Use try-catch for database operations
- Return result objects with Success flag and Message
- Log all errors to audit log
- Show user-friendly messages in UI

---

## Git Workflow

### Commit Message Format
```
type(scope): description

[optional body]
```

Types:
- `feat` - New feature
- `fix` - Bug fix
- `refactor` - Code refactoring
- `docs` - Documentation
- `test` - Tests
- `chore` - Build, dependencies

Examples:
- `feat(order): add order entry form`
- `fix(profit): correct profit calculation for discounts`
- `docs(readme): update setup instructions`

### Branch Naming
- `feature/order-entry-screen`
- `fix/profit-calculation-bug`
- `docs/update-requirements`

---

## Helpful Resources

### WinForms
- [Microsoft WinForms Docs](https://docs.microsoft.com/en-us/dotnet/desktop/winforms/)
- DataGridView for listing
- TextBox for input
- Button/Label for UI

### SQLite
- [SQLite C# Tutorial](https://www.sqlite.org/lang.html)
- Use parameterized queries to prevent SQL injection

### BCrypt
- [BCrypt.Net-Core](https://github.com/BcryptNet/bcrypt.net)
- Never store plain passwords

---

## FAQ

**Q: How do I add a new form?**
A: Create a new class in `src/BookStoreApp.UI/Forms/` inheriting from `Form`, implement UI in designer or code-behind.

**Q: How do I add a new service?**
A: Create class in `src/BookStoreApp.Business/Services/` with public methods for operations.

**Q: How do I add a database table?**
A: Update `config/database-schema.sql` and create corresponding model in `Models/DomainModels.cs`.

**Q: Where do I put validation logic?**
A: In service classes (e.g., ProfitCalculationService validates discounts).

**Q: How do I test locally without Supabase?**
A: Use SQLite only - all features work offline. SyncService is optional for MVP.

---

## Contact & Support

For issues or questions during development, refer to:
1. REQUIREMENTS.md for business logic
2. Code comments for implementation details
3. Test data scripts for testing

Good luck! 🚀
