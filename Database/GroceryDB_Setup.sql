-- =====================================================================
-- نظام بقالات وسوبرات (الإصدار 3.0 Hybrid - أوفلاين & أونلاين)
-- سكربت إنشاء قاعدة البيانات الكامل مع الفهارس والتريجرز والبروسيجرز
-- =====================================================================

IF DB_ID ('GroceryDB') IS NULL CREATE DATABASE GroceryDB;
GO

USE GroceryDB;
GO

-- ==================== 1. إنشاء الجداول مع Clustered Index ====================

CREATE TABLE Users (
    Id INT IDENTITY (1, 1) PRIMARY KEY CLUSTERED,
    Username NVARCHAR (100) NOT NULL UNIQUE,
    Password NVARCHAR (100) NOT NULL,
    FullName NVARCHAR (150) NOT NULL,
    Role NVARCHAR (50) NOT NULL
);

CREATE TABLE Settings (
    [Key] NVARCHAR(100) PRIMARY KEY CLUSTERED,
    [Value] NVARCHAR(500)
);

CREATE TABLE Products (
    Id INT IDENTITY (1, 1) PRIMARY KEY CLUSTERED,
    Barcode NVARCHAR (100) NOT NULL,
    Name NVARCHAR (200) NOT NULL,
    Category NVARCHAR (100),
    Unit NVARCHAR (50),
    CostPrice FLOAT NOT NULL,
    Price FLOAT NOT NULL,
    Quantity INT NOT NULL,
    MinStock INT NOT NULL,
    ExpiryDate NVARCHAR (30)
);

CREATE TABLE Customers (
    Id INT IDENTITY (1, 1) PRIMARY KEY CLUSTERED,
    Name NVARCHAR (150) NOT NULL,
    Phone NVARCHAR (50),
    Address NVARCHAR (250)
);

CREATE TABLE CustomerLedger (
    Id INT IDENTITY (1, 1) PRIMARY KEY CLUSTERED,
    CustomerId INT NOT NULL,
    TransactionType NVARCHAR (50) NOT NULL,
    Amount FLOAT NOT NULL,
    Notes NVARCHAR (300),
    TransDate NVARCHAR (50) NOT NULL
);

CREATE TABLE Suppliers (
    Id INT IDENTITY (1, 1) PRIMARY KEY CLUSTERED,
    Name NVARCHAR (150) NOT NULL,
    Phone NVARCHAR (50),
    Company NVARCHAR (150)
);

CREATE TABLE Purchases (
    Id INT IDENTITY (1, 1) PRIMARY KEY CLUSTERED,
    SupplierId INT NOT NULL,
    SupplierName NVARCHAR (150),
    ProductId INT NOT NULL,
    ProductName NVARCHAR (200),
    Quantity INT NOT NULL,
    UnitCost FLOAT NOT NULL,
    TotalCost FLOAT NOT NULL,
    PurchaseDate NVARCHAR (50) NOT NULL
);

CREATE TABLE Sales (
    Id INT IDENTITY (1, 1) PRIMARY KEY CLUSTERED,
    InvoiceNo NVARCHAR (50) NOT NULL,
    Cashier NVARCHAR (150),
    CustomerId INT NULL,
    CustomerName NVARCHAR (150),
    PaymentMethod NVARCHAR (100),
    SubTotal FLOAT NOT NULL,
    Discount FLOAT NOT NULL,
    Total FLOAT NOT NULL,
    PaidAmount FLOAT NOT NULL,
    ChangeAmount FLOAT NOT NULL,
    TotalCost FLOAT NOT NULL,
    Profit FLOAT NOT NULL,
    SaleDate NVARCHAR (50) NOT NULL
);

CREATE TABLE SaleItems (
    Id INT IDENTITY (1, 1) PRIMARY KEY CLUSTERED,
    SaleId INT NOT NULL,
    ProductId INT NOT NULL,
    ProductName NVARCHAR (200),
    Unit NVARCHAR (50),
    Quantity INT NOT NULL,
    UnitPrice FLOAT NOT NULL,
    CostPrice FLOAT NOT NULL,
    LineTotal FLOAT NOT NULL
);

CREATE TABLE Returns (
    Id INT IDENTITY (1, 1) PRIMARY KEY CLUSTERED,
    SaleId INT NOT NULL,
    InvoiceNo NVARCHAR (50),
    ProductId INT NOT NULL,
    ProductName NVARCHAR (200),
    ReturnedQty INT NOT NULL,
    RefundAmount FLOAT NOT NULL,
    ReturnType NVARCHAR (100),
    ReturnDate NVARCHAR (50) NOT NULL,
    Cashier NVARCHAR (150)
);

-- جدول سجل المراقبة لتطبيق Clustered Index بشكل صريح
CREATE TABLE AuditLog (
    LogId INT IDENTITY (1, 1) NOT NULL,
    ActionType NVARCHAR (50) NOT NULL,
    TableName NVARCHAR (50) NOT NULL,
    Details NVARCHAR (500),
    ActionDate DATETIME NOT NULL DEFAULT GETDATE ()
);
GO

-- ==================== 2. الفهارس (Clustered & Non-Clustered Indexes) ====================

CREATE CLUSTERED INDEX IX_AuditLog_ActionDate ON AuditLog (ActionDate DESC, LogId DESC);

CREATE UNIQUE NONCLUSTERED INDEX IX_Products_Barcode ON Products (Barcode);

CREATE NONCLUSTERED INDEX IX_Products_Name ON Products (Name);
GO

-- ==================== 3. التريجرز (Triggers) ====================

-- تريجر 1: تسجيل كل إضافة أو تعديل أو حذف للأصناف تلقائياً في AuditLog
CREATE TRIGGER trg_Products_Audit
ON Products
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
        INSERT INTO AuditLog (ActionType, TableName, Details)
        SELECT N'إضافة صنف', N'Products', N'صنف: ' + Name + N' | السعر: ' + CAST(Price AS NVARCHAR(30)) + N' | الكمية: ' + CAST(Quantity AS NVARCHAR(20))
        FROM inserted;
    ELSE IF EXISTS (SELECT 1 FROM deleted) AND NOT EXISTS (SELECT 1 FROM inserted)
        INSERT INTO AuditLog (ActionType, TableName, Details)
        SELECT N'حذف صنف', N'Products', N'تم حذف الصنف: ' + Name + N' (رقم ' + CAST(Id AS NVARCHAR(20)) + N')'
        FROM deleted;
    ELSE IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
        INSERT INTO AuditLog (ActionType, TableName, Details)
        SELECT N'تعديل صنف', N'Products', N'تم تعديل الصنف: ' + i.Name + N' | الكمية الحالية: ' + CAST(i.Quantity AS NVARCHAR(20))
        FROM inserted i;
END
GO

-- تريجر 2: خصم الكمية من المخزون تلقائياً لحظة تسجيل صنف في فاتورة بيع
CREATE TRIGGER trg_DeductStockOnSale
ON SaleItems
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE p
    SET p.Quantity = CASE WHEN p.Quantity - i.Quantity < 0 THEN 0 ELSE p.Quantity - i.Quantity END
    FROM Products p
    INNER JOIN inserted i ON p.Id = i.ProductId;
END
GO

-- تريجر 3: إعادة الكمية للمخزون تلقائياً عند تسجيل مرتجع
CREATE TRIGGER trg_RestoreStockOnReturn
ON Returns
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE p
    SET p.Quantity = p.Quantity + i.ReturnedQty
    FROM Products p
    INNER JOIN inserted i ON p.Id = i.ProductId;
END
GO

-- تريجر 4: زيادة المخزون وتحديث التكلفة تلقائياً عند تسجيل فاتورة شراء من مورد
CREATE TRIGGER trg_AddStockOnPurchase
ON Purchases
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE p
    SET p.Quantity = p.Quantity + i.Quantity,
        p.CostPrice = i.UnitCost
    FROM Products p
    INNER JOIN inserted i ON p.Id = i.ProductId;
END
GO

-- ==================== 4. البروسيجرز (Stored Procedures) ====================

CREATE PROCEDURE sp_AddProduct
    @Barcode NVARCHAR(100), @Name NVARCHAR(200), @Category NVARCHAR(100),
    @Unit NVARCHAR(50), @CostPrice FLOAT, @Price FLOAT,
    @Quantity INT, @MinStock INT, @ExpiryDate NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Products (Barcode, Name, Category, Unit, CostPrice, Price, Quantity, MinStock, ExpiryDate)
    VALUES (@Barcode, @Name, @Category, @Unit, @CostPrice, @Price, @Quantity, @MinStock, @ExpiryDate);
END
GO

CREATE PROCEDURE sp_UpdateProduct
    @Id INT, @Barcode NVARCHAR(100), @Name NVARCHAR(200), @Category NVARCHAR(100),
    @Unit NVARCHAR(50), @CostPrice FLOAT, @Price FLOAT,
    @Quantity INT, @MinStock INT, @ExpiryDate NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Products
    SET Barcode=@Barcode, Name=@Name, Category=@Category, Unit=@Unit,
        CostPrice=@CostPrice, Price=@Price, Quantity=@Quantity, MinStock=@MinStock, ExpiryDate=@ExpiryDate
    WHERE Id = @Id;
END
GO

CREATE PROCEDURE sp_DeleteProduct
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM Products WHERE Id = @Id;
END
GO

CREATE PROCEDURE sp_AddCustomer
    @Name NVARCHAR(150), @Phone NVARCHAR(50), @Address NVARCHAR(250)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Customers (Name, Phone, Address) VALUES (@Name, @Phone, @Address);
END
GO

CREATE PROCEDURE sp_AddCustomerLedger
    @CustomerId INT, @TransactionType NVARCHAR(50), @Amount FLOAT, @Notes NVARCHAR(300), @TransDate NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO CustomerLedger (CustomerId, TransactionType, Amount, Notes, TransDate)
    VALUES (@CustomerId, @TransactionType, @Amount, @Notes, @TransDate);
END
GO

CREATE PROCEDURE sp_AddSupplier
    @Name NVARCHAR(150), @Phone NVARCHAR(50), @Company NVARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Suppliers (Name, Phone, Company) VALUES (@Name, @Phone, @Company);
END
GO

CREATE PROCEDURE sp_AddPurchase
    @SupplierId INT, @SupplierName NVARCHAR(150), @ProductId INT, @ProductName NVARCHAR(200),
    @Quantity INT, @UnitCost FLOAT, @TotalCost FLOAT, @PurchaseDate NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Purchases (SupplierId, SupplierName, ProductId, ProductName, Quantity, UnitCost, TotalCost, PurchaseDate)
    VALUES (@SupplierId, @SupplierName, @ProductId, @ProductName, @Quantity, @UnitCost, @TotalCost, @PurchaseDate);
END
GO

CREATE PROCEDURE sp_CreateSale
    @InvoiceNo NVARCHAR(50), @Cashier NVARCHAR(150), @CustomerId INT, @CustomerName NVARCHAR(150),
    @PaymentMethod NVARCHAR(100), @SubTotal FLOAT, @Discount FLOAT, @Total FLOAT,
    @PaidAmount FLOAT, @ChangeAmount FLOAT, @TotalCost FLOAT, @Profit FLOAT, @SaleDate NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Sales (InvoiceNo, Cashier, CustomerId, CustomerName, PaymentMethod, SubTotal, Discount, Total, PaidAmount, ChangeAmount, TotalCost, Profit, SaleDate)
    VALUES (@InvoiceNo, @Cashier, @CustomerId, @CustomerName, @PaymentMethod, @SubTotal, @Discount, @Total, @PaidAmount, @ChangeAmount, @TotalCost, @Profit, @SaleDate);
    SELECT CAST(SCOPE_IDENTITY() AS INT);
END
GO

CREATE PROCEDURE sp_AddSaleItem
    @SaleId INT, @ProductId INT, @ProductName NVARCHAR(200), @Unit NVARCHAR(50),
    @Quantity INT, @UnitPrice FLOAT, @CostPrice FLOAT, @LineTotal FLOAT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO SaleItems (SaleId, ProductId, ProductName, Unit, Quantity, UnitPrice, CostPrice, LineTotal)
    VALUES (@SaleId, @ProductId, @ProductName, @Unit, @Quantity, @UnitPrice, @CostPrice, @LineTotal);
END
GO

CREATE PROCEDURE sp_ProcessReturn
    @SaleId INT, @InvoiceNo NVARCHAR(50), @ProductId INT, @ProductName NVARCHAR(200),
    @ReturnedQty INT, @RefundAmount FLOAT, @ReturnType NVARCHAR(100), @ReturnDate NVARCHAR(50), @Cashier NVARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @UnitCost FLOAT = 0;
    SELECT TOP 1 @UnitCost = CostPrice FROM SaleItems WHERE SaleId = @SaleId AND ProductId = @ProductId;

    UPDATE SaleItems
    SET Quantity = CASE WHEN Quantity - @ReturnedQty < 0 THEN 0 ELSE Quantity - @ReturnedQty END,
        LineTotal = CASE WHEN LineTotal - @RefundAmount < 0 THEN 0 ELSE LineTotal - @RefundAmount END
    WHERE SaleId = @SaleId AND ProductId = @ProductId;

    UPDATE Sales
    SET Total = CASE WHEN Total - @RefundAmount < 0 THEN 0 ELSE Total - @RefundAmount END,
        TotalCost = CASE WHEN TotalCost - (@UnitCost * @ReturnedQty) < 0 THEN 0 ELSE TotalCost - (@UnitCost * @ReturnedQty) END,
        Profit = (CASE WHEN Total - @RefundAmount < 0 THEN 0 ELSE Total - @RefundAmount END) -
                 (CASE WHEN TotalCost - (@UnitCost * @ReturnedQty) < 0 THEN 0 ELSE TotalCost - (@UnitCost * @ReturnedQty) END)
    WHERE Id = @SaleId;

    INSERT INTO Returns (SaleId, InvoiceNo, ProductId, ProductName, ReturnedQty, RefundAmount, ReturnType, ReturnDate, Cashier)
    VALUES (@SaleId, @InvoiceNo, @ProductId, @ProductName, @ReturnedQty, @RefundAmount, @ReturnType, @ReturnDate, @Cashier);
END
GO

CREATE PROCEDURE sp_AddUser
    @Username NVARCHAR(100), @Password NVARCHAR(100), @FullName NVARCHAR(150), @Role NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Users (Username, Password, FullName, Role) VALUES (@Username, @Password, @FullName, @Role);
END
GO

CREATE PROCEDURE sp_DeleteUser
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM Users WHERE Id = @Id;
END
GO

CREATE PROCEDURE sp_UpsertSetting
    @Key NVARCHAR(100), @Value NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Settings WHERE [Key] = @Key)
        UPDATE Settings SET [Value] = @Value WHERE [Key] = @Key;
    ELSE
        INSERT INTO Settings ([Key], [Value]) VALUES (@Key, @Value);
END
GO

-- ==================== 5. البيانات الافتراضية ====================

IF NOT EXISTS (
    SELECT 1
    FROM Users
) BEGIN
INSERT INTO
    Users (
        Username,
        Password,
        FullName,
        Role
    )
VALUES (
        N'admin',
        N'1234',
        N'المدير العام',
        N'مدير النظام'
    );

INSERT INTO
    Users (
        Username,
        Password,
        FullName,
        Role
    )
VALUES (
        N'cashier',
        N'1234',
        N'كاشير الصندوق',
        N'كاشير'
    );

END

EXEC sp_UpsertSetting N'StoreName', N'نظام بقالات وسوبرات';

EXEC sp_UpsertSetting N'StorePhone', N'777000111';

EXEC sp_UpsertSetting N'StoreAddress', N'الشارع الرئيسي';

EXEC sp_UpsertSetting N'Currency', N'ريال';

EXEC sp_UpsertSetting N'ReceiptFooter',
N'شكراً لتسوقكم معنا — نسعد بخدمتكم دائماً';
GO