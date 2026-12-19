# TICK watch store

TICK is an academic watch-store project built on nopCommerce 5.00.2. It includes a custom Prata theme, an Arabic/English catalog, product filters, a coupon offer, showroom concepts and a Gemini-powered shopping assistant.

## Requirements

- .NET SDK 10 (see `global.json`)
- SQL Server with permission to create a database
- Windows PowerShell or PowerShell 7 for the seed script
- A Gemini API key for live AI recommendations

## Run locally

1. Clone this repository and open a terminal in its root.
2. Run `dotnet restore src/NopCommerce.sln` and `dotnet build src/NopCommerce.sln`.
3. Start the web project with `dotnet run --project src/Presentation/Nop.Web`. Open the URL printed in the terminal.
4. Complete the nopCommerce installer with a **new SQL Server database**. Create your own admin account and leave sample data disabled. Stop the website after installation.
5. From the repository root run `powershell -NoProfile -ExecutionPolicy Bypass -File deploy/Initialize-Tick.ps1 -ConfirmFreshInstall`. The script reads the local installation connection string by default. You can instead set `TICK_SQL_CONNECTION` in your environment.
6. Set `GEMINI_API_KEY` in your environment. Optionally set `GEMINI_MODEL` to a model available to your Google API project. Restart the terminal and website after changing environment variables.
7. Start the website again with `dotnet run --project src/Presentation/Nop.Web`. Open the homepage, browse collections, try filters, the assistant and the TICKSELECT offer on eligible products.

The seed replaces catalog, language resources, topics and selected settings. It refuses databases with products or orders. Use a fresh installation only. Never run it against a live store. The included seed contains catalog content, images and project settings, and excludes customer accounts, orders and API credentials.

## Notes

- The showroom section is a visual concept. The project does not claim physical stores or real stock.
- Checkout is a local demonstration using the check/money-order payment method. No real payment is collected.
- Gemini needs internet access and a valid API key. The key is read on the server and should never be committed.
- Product images and trademarks belong to their respective owners. Prices are project references.
- nopCommerce source and license information are included. See `LICENSE.md`.
