# Order Management — Clean Code Refactoring

This repository contains the original and refactored versions of the **Order Management** application. The goal of this refactoring is to make the code easier to read, understand, and maintain while keeping the exact same behavior.

## Clean Code Principles Applied

### 1. One Job per Component (Single Responsibility)
Previously, a single block of code handled everything at once—checking inputs, calculating discounts, updating stock, printing receipts, saving history, and sending notifications.
Now, each of these responsibilities is separated into its own dedicated part so that every component has one clear purpose.

### 2. Grouping Related Information (Clean Inputs)
Instead of passing eight separate pieces of information into the order process, related details are grouped together (such as customer information and order details). This makes the process much simpler to call and easier to understand.

### 3. Small, Focused Steps
Large, lengthy steps were broken down into smaller, well-named actions. The main order flow now reads like a clear step-by-step summary, with the finer details handled in smaller helper steps.

### 4. Early Checks (Fail Fast)
All checks—such as verifying that items exist, customer details are filled in, the payment method is valid, and stock is available—are performed right at the start. If anything is missing or invalid, the process stops immediately with a clear message instead of nesting checks deep inside the flow.

### 5. Simple Lookup Tables Instead of Long Conditions
Instead of long chains of repeated conditions for discount codes and payment methods, simple lookup lists are used. Adding a new discount code or payment method in the future requires minimal effort and does not clutter the main logic.

### 6. Flexible Connections Between Parts
The main order processor relies on general contracts rather than being tightly tied to specific implementations (like console printing or file saving). This makes it easy to swap how receipts are shown, how notifications are sent, or how history is saved without changing the core order logic.

### 7. Removing Unnecessary and Unused Code
Placeholder code that did nothing, repeated text dividers, and unnecessary stored state were removed to keep the codebase clean and free of clutter.
