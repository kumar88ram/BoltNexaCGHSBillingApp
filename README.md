# BoltNexa CGHS Billing App

BoltNexa CGHS Billing App is a free Windows desktop application for hospitals, clinics and diagnostic centres in India that prepare bills using Central Government Health Scheme (CGHS) rates. Billing staff can look up procedures, calculate charges in Indian rupees, print invoices and retrieve past bills without an internet connection.

**[Download the Windows installer for version 1.0.0](https://github.com/kumar88ram/BoltNexaCGHSBillingApp/raw/refs/heads/main/Installer/BoltNexa_CGHS_Billing_Setup_v1.0.0.exe)** · [Project files](https://github.com/kumar88ram/BoltNexaCGHSBillingApp) · [BoltNexa](https://boltnexa.com)

The desktop app is offered free of charge to all users. This is an independent product of Webunitech Solutions LLP. It does not submit claims to CGHS or verify beneficiary eligibility.

## How it helps billing staff

- **Find a rate quickly.** Search the bundled catalogue of 2,594 tests and procedures by CGHS code or name. Use **CGHS Rates (F4)** to look up a price without starting a bill.
- **Reduce manual calculations.** Select the hospital category, city tier and ward type. The app uses those choices to price each item and calculates the total after discounts.
- **Keep the counter running offline.** Rates, settings and saved bills stay on the computer. Staff can retrieve and reprint a bill without entering the patient details again.

## Install and set up

1. Download and run `BoltNexa_CGHS_Billing_Setup_v1.0.0.exe` on Windows. Use a folder where the billing account can write to the database.
2. Open **BoltNexa CGHS Billing App** from the Start menu. If Windows reports a missing framework, install the [.NET 8 Desktop Runtime for Windows](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) and reopen the app.
3. Open **Settings (F9)**. Replace the sample details with your hospital or centre name, CGHS empanelment code, address, phone number and receipt footer. Select **Save Settings**.
4. Before billing patients, compare the bundled rates with the latest CGHS schedule applicable to your facility. The offline catalogue does not update automatically.

## Prepare a bill

1. Open **Billing Counter (F2)**. Choose **NABH** or **NON-NABH**, city tier **I**, **II** or **III**, and **General Ward**, **Semi-Private** or **Private Ward**.
2. Enter the patient's name. Add the beneficiary ID, CGHS card number, mobile number, age, gender and referring doctor or department as applicable.
3. Search by code or name, such as `CBC`. Select the matching procedure, check **Rate Preview**, enter the quantity and choose **Add** or press **Enter**. Repeat for each item.
4. If you change the category, tier or ward, select **Recalculate Rates** and review each line before saving.
5. Choose **Cash**, **UPI / QR**, **Debit / Credit Card** or **CGHS Credit Claim**. This records the payment mode. Complete payment collection or claim submission separately.
6. Enter any remarks and discount in rupees. Check the gross and net amounts. Choose **Save Only** or **Save & Print (F5)**. In the preview, select **Print Invoice**.

To print another copy, open **Bill History (F3)**, search for the saved bill, confirm the patient and bill number, then select **Re-Print**.

## Protect and back up billing records

The app stores patient details, bills, settings and rates in `cghs_master.db` beside `BoltNexaCghsBilling.exe`. Each installation uses its own local database. Bills do not automatically sync across computers.

Close the app before copying the database to a secure backup location. Back it up regularly and before upgrades. Restrict access to authorised staff and keep live databases out of public repositories. The supplied installer preserves an existing database during reinstallation and leaves it behind after uninstalling. Replacing it with a fresh catalogue would also replace your saved records.

## Run from source

On Windows, install the .NET 8 SDK and run these commands from the repository root using a clean development copy of the bundled database.

```powershell
dotnet restore .\BoltNexaCghsBilling\BoltNexaCghsBilling.csproj
dotnet run --project .\BoltNexaCghsBilling\BoltNexaCghsBilling.csproj
```

The application uses C# and WPF for the desktop interface, with Dapper and Microsoft.Data.Sqlite for local storage. The project copies its bundled database to the build output. The Inno Setup script in the repository root packages files from `Publish`. Update its absolute paths for your machine before building an installer.
