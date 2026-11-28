# National Bank Management System

حل Session 04 Assignment (EF Core Code-First + SQL Server) - Console Application.

## المتطلبات

- .NET 8 SDK
- SQL Server شغال عندك (LocalDB أو SQLEXPRESS أو full instance)

## خطوات التشغيل

1. افتح الـ Package Manager Console (أو الـ terminal) في فولدر المشروع.

2. عدّل الـ connection string لو محتاج:
   - مكانه في `Data/BankDbContext.cs` جوه `OnConfiguring`.
   - متظبط على السيرفر بتاعك: `Server=GALAL\SQLEXPRESS;Database=NationalBankDb;Trusted_Connection=True;TrustServerCertificate=True`

3. نفّذ الـ migration عشان تتعمل الداتابيز (مع الـ seeding بتاع Branch وManager):

   ```
   dotnet ef database update
   ```

   (لو `dotnet ef` مش متسطب: `dotnet tool install --global dotnet-ef`)

4. شغّل البرنامج:

   ```
   dotnet run
   ```

   البرنامج بيعمل `Migrate()` تلقائيًا في أول سطر، فحتى لو ما عملتش الخطوة 3 الداتابيز هتتعمل عند التشغيل.

## لو حصلت أي مشكلة مع ملفات الـ Migrations

امسح فولدر `Migrations` وولّدها من الأول بنفسك:

```
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## محتويات المشروع

| الملف | الوظيفة |
|---|---|
| `Models/` | الكلاسات: Branch, Manager, Account, Customer, CustomerAccount, Transaction + الـ Enums |
| `Data/BankDbContext.cs` | الـ DbContext + Fluent API configurations + Seeding |
| `Migrations/` | الـ InitialCreate migration |
| `Program.cs` | المنيو التفاعلي (الخيارات 1-5 + 0 للخروج) |

## ملاحظات

- `CustomerAccount` هو الـ join entity للعلاقة M:M بين Customer وAccount، وشايل OwnershipType وOwnershipStartDate وAccountStatus.
- خيار 4 بيمسح الـ ownership link، ولو ده كان آخر owner للحساب بيمسح الحساب نفسه كمان.
- خيار 5 بيستخدم Eager Loading (`Include` + `ThenInclude`) عشان يحمّل حسابات كل عميل والفرع بتاعها في query واحدة.
- كل الإدخالات متحمية: لو المستخدم كتب حروف مكان رقم البرنامج بيطلب منه يعيد الإدخال من غير ما يقع.
