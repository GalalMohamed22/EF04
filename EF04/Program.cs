using System.Text;
using Microsoft.EntityFrameworkCore;
using EF04.Data;
using EF04.Models;

namespace EF04;

internal class Program
{
    private static BankDbContext db = new BankDbContext();

    private static void Main()
    {


        bool exit = false;
        while (!exit)
        {
            Console.Clear();
            DrawMenu();

            string choice = Console.ReadLine()?.Trim();
            Console.WriteLine();

            switch (choice)
            {
                case "1": AddCustomer(); break;
                case "2": OpenAccount(); break;
                case "3": UpdateAccountStatus(); break;
                case "4": RemoveAccountFromCustomer(); break;
                case "5": ListCustomers(); break;
                case "0": exit = true; break;
                default:
                    Warn("Invalid choice. Please enter a number from the menu.");
                    Pause();
                    break;
            }
        }

        db.Database.CloseConnection();
        db.Dispose(); // close the connection
    }

    // ------------------------------------------------ Menu ------------------------------------------------

    private static void DrawMenu()
    {
        Console.WriteLine("========================================");
        Console.WriteLine("    National Bank — Management");
        Console.WriteLine("========================================");
        Console.WriteLine("  1) Add a new Customer");
        Console.WriteLine("  2) Open a new Account for a Customer");
        Console.WriteLine("  3) Update Account Status (Active / Closed)");
        Console.WriteLine("  4) Remove an Account from a Customer");
        Console.WriteLine("  5) List all Customers (with accounts)");
        Console.WriteLine("  0) Exit");
        Console.WriteLine("----------------------------------------");
        Console.Write("  Enter choice: ");
    }

    // ---------------------------------------- Option 1: Add Customer --------------------------------------

    private static void AddCustomer()
    {
        Console.WriteLine("--- Add New Customer ---");

        string fullName = ReadRequired("Full Name      : ");
        string nationalId = ReadValidated("National ID    : ",
            s => s.Length == 14 && s.All(char.IsDigit),
            "National ID must be exactly 14 digits.");

        // National ID must be unique
        if (db.Customers.Any(c => c.NationalId == nationalId))
        {
            Warn($"A customer with National ID {nationalId} already exists.");
            Pause();
            return;
        }

        DateTime dob = ReadDate("Date of Birth  : (yyyy-MM-dd) ");
        string email = ReadValidated("Email          : ",
            s => s.Contains('@') && s.Contains('.'),
            "Please enter a valid email address.");
        string phone = ReadValidated("Phone          : ",
            s => s.Length is >= 7 and <= 15 && s.All(char.IsDigit),
            "Phone must be 7-15 digits.");
        string address = ReadRequired("Address        : ");

        Console.WriteLine("Customer Type:");
        Console.WriteLine("    1) Individual");
        Console.WriteLine("    2) Business");
        int typeChoice = ReadChoice("Choice: ", 1, 2);

        var customer = new Customer
        {
            FullName = fullName,
            NationalId = nationalId,
            DateOfBirth = dob,
            Email = email,
            PhoneNumber = phone,
            Address = address,
            CustomerType = typeChoice == 1 ? CustomerType.Individual : CustomerType.Business
        };

        db.Customers.Add(customer);
        db.SaveChanges();

        Success($"Customer created successfully. CustomerId = {customer.Id}");
        Pause();
    }

    // ---------------------------------------- Option 2: Open Account --------------------------------------

    private static void OpenAccount()
    {
        Console.WriteLine("--- Open New Account ---");

        string accountNumber = ReadRequired("Account Number : ");

        if (db.Accounts.Any(a => a.AccountNumber == accountNumber))
        {
            Warn($"Account '{accountNumber}' already exists.");
            Pause();
            return;
        }

        Console.WriteLine("Account Type:");
        Console.WriteLine("    1) Savings");
        Console.WriteLine("    2) Current");
        Console.WriteLine("    3) Business");
        int typeChoice = ReadChoice("Choice: ", 1, 3);

        string branchCode = ReadRequired("Branch Code    : ");
        int customerId = ReadInt("Customer Id    : ");

        Console.WriteLine("Ownership Role:");
        Console.WriteLine("    1) Primary");
        Console.WriteLine("    2) CoHolder");
        int roleChoice = ReadChoice("Choice: ", 1, 2);

        // Verify that the branch and the customer exist before creating the account
        Info($"Validating branch '{branchCode}' and customer #{customerId}...");

        var branch = db.Branches.Find(branchCode);
        if (branch == null)
        {
            Warn($"Branch '{branchCode}' does not exist.");
            Pause();
            return;
        }

        var customer = db.Customers.Find(customerId);
        if (customer == null)
        {
            Warn($"Customer #{customerId} does not exist.");
            Pause();
            return;
        }

        // Prevent a duplicate ownership link for the same pair
        if (db.CustomerAccounts.Find(customerId, accountNumber) != null)
        {
            Warn($"Customer #{customerId} is already an owner of account '{accountNumber}'.");
            Pause();
            return;
        }

        var account = new Account
        {
            AccountNumber = accountNumber,
            AccountType = typeChoice switch
            {
                1 => AccountType.Savings,
                2 => AccountType.Current,
                _ => AccountType.Business
            },
            CurrentBalance = 0m,
            OpeningDate = DateTime.Today,
            BranchCode = branch.Code
        };

        var link = new CustomerAccount
        {
            CustomerId = customer.Id,
            AccountNumber = account.AccountNumber,
            OwnershipType = roleChoice == 1 ? OwnershipType.Primary : OwnershipType.CoHolder,
            OwnershipStartDate = DateTime.Today,
            AccountStatus = AccountStatus.Active
        };

        db.Accounts.Add(account);
        db.CustomerAccounts.Add(link);
        db.SaveChanges();

        Success($"Account '{accountNumber}' created and linked to customer {customerId} as {link.OwnershipType} owner.");
        Pause();
    }

    // ------------------------------------ Option 3: Update Account Status ---------------------------------

    private static void UpdateAccountStatus()
    {
        Console.WriteLine("--- Update Account Status ---");

        string accountNumber = ReadRequired("Account Number : ");
        int customerId = ReadInt("Customer Id    : ");

        var link = db.CustomerAccounts.Find(customerId, accountNumber);
        if (link == null)
        {
            Warn($"No ownership link found for account '{accountNumber}' and customer #{customerId}.");
            Pause();
            return;
        }

        Console.WriteLine("New Status:");
        Console.WriteLine("    1) Active");
        Console.WriteLine("    2) Closed");
        int statusChoice = ReadChoice("Choice: ", 1, 2);

        link.AccountStatus = statusChoice == 1 ? AccountStatus.Active : AccountStatus.Closed;
        db.SaveChanges();

        Success($"Status updated to {link.AccountStatus}.");
        Pause();
    }

    // ---------------------------------- Option 4: Remove Account From Customer --------------------------

    private static void RemoveAccountFromCustomer()
    {
        Console.WriteLine("--- Remove Account From Customer ---");

        string accountNumber = ReadRequired("Account Number : ");
        int customerId = ReadInt("Customer Id    : ");

        var link = db.CustomerAccounts.Find(customerId, accountNumber);
        if (link == null)
        {
            Warn($"No ownership link found for account '{accountNumber}' and customer #{customerId}.");
            Pause();
            return;
        }

        db.CustomerAccounts.Remove(link);
        db.SaveChanges();

        Success("  Ownership link deleted.");

        // An account must always have at least one owner:
        // if this was the last owner, the account itself is removed.
        bool hasOtherOwners = db.CustomerAccounts.Any(ca => ca.AccountNumber == accountNumber);
        if (!hasOtherOwners)
        {
            var account = db.Accounts.Find(accountNumber);
            if (account != null)
            {
                db.Accounts.Remove(account);
                db.SaveChanges();
                Info($"      That was the last owner — account '{accountNumber}' was also removed.");
            }
        }

        Pause();
    }

    // --------------------------------------- Option 5: List Customers -------------------------------------

    private static void ListCustomers()
    {
        Console.WriteLine("--- All Customers ---");

        // Eager loading: each customer's CustomerAccount rows AND the account
        // (with its branch) behind each one - all in a single round trip.
        var customers = db.Customers
            .Include(c => c.CustomerAccounts)
                .ThenInclude(ca => ca.Account)
                    .ThenInclude(a => a.Branch)
            .OrderBy(c => c.Id)
            .ToList();

        if (customers.Count == 0)
        {
            Console.WriteLine("  (no customers yet)");
        }

        foreach (var c in customers)
        {
            Console.WriteLine($"  #{c.Id} {c.FullName} ({c.CustomerType})");

            if (c.CustomerAccounts.Count == 0)
            {
                Console.WriteLine("      (no accounts)");
            }
            else
            {
                foreach (var ca in c.CustomerAccounts.OrderBy(x => x.AccountNumber))
                {
                    Console.WriteLine($"      {ca.Account.AccountNumber,-10} {ca.Account.AccountType,-8} " +
                                      $"Balance: {ca.Account.CurrentBalance,12:N2}   {ca.OwnershipType,-8} " +
                                      $"{ca.AccountStatus,-7} @ {ca.Account.Branch.Name}");
                }
            }
        }

        Pause();
    }

    // ------------------------------------------------ Helpers ----------------------------------------------

    // Keeps asking until the user enters a whole number.
    private static int ReadInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = Console.ReadLine()?.Trim();
            if (int.TryParse(input, out int value))
                return value;
            Warn("Please enter a valid number.");
        }
    }

    // Keeps asking until the user enters a number between min and max.
    private static int ReadChoice(string prompt, int min, int max)
    {
        while (true)
        {
            int value = ReadInt(prompt);
            if (value >= min && value <= max)
                return value;
            Warn($"Please enter a number between {min} and {max}.");
        }
    }

    // Keeps asking until the user enters a non-empty value.
    private static string ReadRequired(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = Console.ReadLine()?.Trim();
            if (!string.IsNullOrEmpty(input))
                return input;
            Warn("This field is required.");
        }
    }

    // Keeps asking until the value passes the given validation rule.
    private static string ReadValidated(string prompt, Func<string, bool> isValid, string errorMessage)
    {
        while (true)
        {
            string input = ReadRequired(prompt);
            if (isValid(input))
                return input;
            Warn(errorMessage);
        }
    }

    // Keeps asking until the user enters a valid past date in yyyy-MM-dd format.
    private static DateTime ReadDate(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = Console.ReadLine()?.Trim();
            if (DateTime.TryParseExact(input, "yyyy-MM-dd", null,
                    System.Globalization.DateTimeStyles.None, out DateTime value))
            {
                if (value < DateTime.Today)
                    return value;
                Warn("Date of birth must be in the past.");
            }
            else
            {
                Warn("Please use the format yyyy-MM-dd (for example 2000-01-25).");
            }
        }
    }

    private static void Success(string message)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    private static void Info(string message)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    private static void Warn(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    private static void Pause()
    {
        Console.WriteLine();
        Console.WriteLine("Press any key to return to the menu...");
        Console.ReadKey(true);
    }
}
