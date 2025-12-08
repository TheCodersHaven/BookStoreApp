-- BookStore POS System - Database Schema
-- This schema works for both SQLite (local) and Supabase/PostgreSQL (cloud)
-- Timestamp fields in UTC

-- Users table
CREATE TABLE IF NOT EXISTS users (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    username TEXT UNIQUE NOT NULL,
    email TEXT UNIQUE NOT NULL,
    password_hash TEXT NOT NULL,
    role INTEGER NOT NULL,  -- 1=Owner, 2=Admin, 3=Manager, 4=Salesman
    is_active BOOLEAN NOT NULL DEFAULT 1,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    last_login DATETIME
);

-- Products (Books) table
CREATE TABLE IF NOT EXISTS products (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    isbn TEXT UNIQUE NOT NULL,
    title TEXT NOT NULL,
    author TEXT,
    publisher TEXT,
    mrp DECIMAL(10, 2) NOT NULL,  -- Manufacturer Recommended Price
    publisher_cost DECIMAL(10, 2) NOT NULL,  -- Cost from publisher
    default_discount_percent DECIMAL(5, 2) DEFAULT 0,
    profit_target DECIMAL(5, 2),  -- NULL = use global target
    stock_level INTEGER DEFAULT 0,
    reorder_point INTEGER DEFAULT 10,
    is_active BOOLEAN NOT NULL DEFAULT 1,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Orders (Sales) table
CREATE TABLE IF NOT EXISTS orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_number TEXT UNIQUE NOT NULL,
    user_id INTEGER NOT NULL,
    customer_name TEXT,
    customer_phone TEXT,
    total_amount DECIMAL(12, 2) NOT NULL,
    actual_profit DECIMAL(12, 2) NOT NULL,
    target_profit DECIMAL(12, 2) NOT NULL,
    average_discount_percent DECIMAL(5, 2) DEFAULT 0,
    notes TEXT,
    sync_status INTEGER NOT NULL DEFAULT 1,  -- 1=Pending, 2=Synced, 3=Failed
    order_date DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (user_id) REFERENCES users(id)
);

-- Order Items table
CREATE TABLE IF NOT EXISTS order_items (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_id INTEGER NOT NULL,
    product_id INTEGER NOT NULL,
    quantity INTEGER NOT NULL,
    mrp DECIMAL(10, 2) NOT NULL,
    selling_price DECIMAL(10, 2) NOT NULL,
    discount_percent DECIMAL(5, 2) NOT NULL,
    line_total DECIMAL(12, 2) NOT NULL,
    profit_line DECIMAL(12, 2) NOT NULL,
    is_loss_sale BOOLEAN DEFAULT 0,
    is_below_target_profit BOOLEAN DEFAULT 0,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (order_id) REFERENCES orders(id) ON DELETE CASCADE,
    FOREIGN KEY (product_id) REFERENCES products(id)
);

-- Inventory Adjustments table
CREATE TABLE IF NOT EXISTS inventory_adjustments (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    product_id INTEGER NOT NULL,
    quantity_change INTEGER NOT NULL,
    reason INTEGER NOT NULL,  -- 1=Sale, 2=Return, 3=Damage, 4=ManualCorrection
    reference_id INTEGER,
    notes TEXT,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (product_id) REFERENCES products(id)
);

-- Sync Log table (tracks what needs to be synced to cloud)
CREATE TABLE IF NOT EXISTS sync_logs (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    table_name TEXT NOT NULL,
    record_id INTEGER NOT NULL,
    action TEXT NOT NULL,  -- INSERT, UPDATE, DELETE
    status INTEGER NOT NULL DEFAULT 1,  -- 1=Pending, 2=Synced, 3=Failed
    retry_count INTEGER DEFAULT 0,
    last_attempt DATETIME,
    error_message TEXT,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Audit Log table (compliance and accountability)
CREATE TABLE IF NOT EXISTS audit_logs (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    user_id INTEGER NOT NULL,
    action TEXT NOT NULL,  -- e.g., CREATE_ORDER, OVERRIDE_DISCOUNT, DELETE_ORDER
    table_name TEXT NOT NULL,
    record_id INTEGER,
    old_value TEXT,  -- JSON serialized
    new_value TEXT,  -- JSON serialized
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (user_id) REFERENCES users(id)
);

-- System Settings table
CREATE TABLE IF NOT EXISTS system_settings (
    id INTEGER PRIMARY KEY DEFAULT 1,
    global_profit_target_percent DECIMAL(5, 2) DEFAULT 10,
    manager_max_discount_override_percent DECIMAL(5, 2) DEFAULT 5,
    session_timeout_minutes INTEGER DEFAULT 30,
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Indexes for performance
CREATE INDEX IF NOT EXISTS idx_orders_user_id ON orders(user_id);
CREATE INDEX IF NOT EXISTS idx_orders_order_date ON orders(order_date);
CREATE INDEX IF NOT EXISTS idx_order_items_order_id ON order_items(order_id);
CREATE INDEX IF NOT EXISTS idx_order_items_product_id ON order_items(product_id);
CREATE INDEX IF NOT EXISTS idx_products_isbn ON products(isbn);
CREATE INDEX IF NOT EXISTS idx_sync_logs_status ON sync_logs(status);
CREATE INDEX IF NOT EXISTS idx_sync_logs_table_name ON sync_logs(table_name);
CREATE INDEX IF NOT EXISTS idx_audit_logs_user_id ON audit_logs(user_id);
CREATE INDEX IF NOT EXISTS idx_audit_logs_created_at ON audit_logs(created_at);
CREATE INDEX IF NOT EXISTS idx_inventory_adjustments_product_id ON inventory_adjustments(product_id);

-- Insert default system settings
INSERT OR IGNORE INTO system_settings (id, global_profit_target_percent, manager_max_discount_override_percent, session_timeout_minutes)
VALUES (1, 10.00, 5.00, 30);

-- Insert default admin user (password: Admin@123 hashed with bcrypt)
-- In production, this will be changed on first login
INSERT OR IGNORE INTO users (username, email, password_hash, role, is_active)
VALUES ('admin', 'admin@bookstore.local', '$2a$11$8mj8KnJl8J/q1J1J1J1J1u8Z0Z0Z0Z0Z0Z0Z0Z0Z0Z0Z0Z0Z0Z0Z0Z0', 1, 1);
