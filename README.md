# PRA e-IMS Real-Time Invoicing MVP

A lightweight, offline-capable Windows invoicing application built with **ASP.NET Core MVC (.NET 10)** and **SQLite** to integrate billing workflows directly with the **Punjab Revenue Authority (PRA) e-IMS** system.

## Features
- **Manual Invoice Entry** with automatic Cash/Card tax rate switching
- **Excel Import & Export** (`.xlsx`) via ClosedXML + downloadable sample template
- **Offline-First Sync Queue** with a background auto-retry worker (`PraSyncBackgroundService`)
- **PRA e-IMS Integration** (`IPraClient`) with a toggleable Mock Mode for testing before receiving a live `POSID`
- **Printable Receipts** with embedded scannable QR codes (`QRCoder`)
- **Configurable Settings** for Business Name, Address, PNTN/NTN, `POSID`, API endpoint, and tax rates

## Tech Stack
- ASP.NET Core MVC (`.NET 10`)
- Entity Framework Core + SQLite
- ClosedXML (Excel import/export)
- QRCoder (QR code generation)

## Quick Start (Local Development)
```powershell
dotnet restore
dotnet run
```
Open the local URL printed in the terminal. The SQLite database (`pra_invoicing.db`) and default settings are created automatically on first run.

## Switching from Mock Mode to Live PRA e-IMS
1. Open **Settings** in the app.
2. Enter the client's **Business Name**, **Address**, **PNTN/NTN**, **POS ID**, and **PRA e-IMS API Endpoint URL**.
3. Uncheck **Use Mock Mode** and click **Save Settings**.

## Publishing for Windows (Self-Contained)
```powershell
dotnet publish -c Release -r win-x64 --self-contained true -o ./publish
```

## Credit Notes / Returns

Synced sale invoices can be reversed from the invoice dashboard using **Reverse**.
The application creates a linked credit note (`InvoiceType = 3`) with `RefUsin`
pointing to the original sale USIN and submits it immediately through the active
PRA client. Duplicate reversals for the same original invoice are blocked.
