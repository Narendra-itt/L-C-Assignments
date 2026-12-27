using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OrderManagement
{
    public class OrderItem
    {
        public required string ProductName { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public int AvailableStock { get; set; }

        public decimal LineTotal => Price * Quantity;

        public void DeductStock()
        {
            AvailableStock -= Quantity;
        }
    }

    public record CustomerInfo(string Name, string Email, string Address);

    public record OrderRequest(
        IReadOnlyList<OrderItem>? Items,
        CustomerInfo Customer,
        string PaymentMethod,
        string? DiscountCode = null,
        bool SendEmail = true,
        bool UpdateInventory = true);

    public record OrderReceipt(
        string OrderId,
        CustomerInfo Customer,
        string PaymentMethod,
        IReadOnlyList<OrderItem> Items,
        decimal Subtotal,
        decimal Discount,
        decimal FinalAmount);

    public record ValidationResult(bool IsValid, string? ErrorMessage = null)
    {
        public static ValidationResult Success() => new(true);
        public static ValidationResult Failure(string errorMessage) => new(false, errorMessage);
    }

    public interface IOrderValidator
    {
        ValidationResult Validate(OrderRequest request);
    }

    public interface IDiscountCalculator
    {
        decimal CalculateDiscount(decimal subtotal, string? discountCode);
    }

    public interface IPaymentProcessor
    {
        bool IsSupported(string paymentMethod);
        string FormatSelectionMessage(string paymentMethod);
    }

    public interface IOrderHistoryRepository
    {
        void Save(OrderReceipt receipt);
        IReadOnlyList<string> GetAllEntries();
    }

    public interface INotificationService
    {
        void SendOrderConfirmation(string email);
    }

    public interface IOrderReceiptPrinter
    {
        void PrintProcessingHeader();
        void PrintValidationError(string errorMessage);
        void PrintPaymentSelection(string paymentMessage);
        void PrintReceipt(OrderReceipt receipt);
        void PrintProcessingFooter();
        void PrintOrderHistory(IReadOnlyList<string> entries);
    }

    public class OrderValidator : IOrderValidator
    {
        private readonly IPaymentProcessor _paymentProcessor;

        public OrderValidator(IPaymentProcessor paymentProcessor)
        {
            _paymentProcessor = paymentProcessor;
        }

        public ValidationResult Validate(OrderRequest request)
        {
            if (request.Items == null || request.Items.Count == 0)
            {
                return ValidationResult.Failure("Order items cannot be empty.");
            }

            var customerResult = ValidateCustomer(request.Customer);
            if (!customerResult.IsValid)
            {
                return customerResult;
            }

            if (!_paymentProcessor.IsSupported(request.PaymentMethod))
            {
                return ValidationResult.Failure("Invalid payment method.");
            }

            return ValidateItems(request.Items);
        }

        private static ValidationResult ValidateCustomer(CustomerInfo customer)
        {
            if (string.IsNullOrEmpty(customer.Name))
            {
                return ValidationResult.Failure("Customer name is required.");
            }

            if (string.IsNullOrEmpty(customer.Email))
            {
                return ValidationResult.Failure("Email is required.");
            }

            if (string.IsNullOrEmpty(customer.Address))
            {
                return ValidationResult.Failure("Address is required.");
            }

            return ValidationResult.Success();
        }

        private static ValidationResult ValidateItems(IReadOnlyList<OrderItem> items)
        {
            foreach (var item in items)
            {
                if (item.Quantity <= 0 || item.Price <= 0)
                {
                    return ValidationResult.Failure("Invalid product details.");
                }

                if (item.Quantity > item.AvailableStock)
                {
                    return ValidationResult.Failure($"Insufficient stock for {item.ProductName}");
                }
            }

            return ValidationResult.Success();
        }
    }

    public class DiscountCalculator : IDiscountCalculator
    {
        private static readonly IReadOnlyDictionary<string, decimal> DiscountRates =
            new Dictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["SAVE10"] = 0.10m,
                ["SAVE20"] = 0.20m,
                ["WELCOME"] = 0.05m
            };

        public decimal CalculateDiscount(decimal subtotal, string? discountCode)
        {
            if (string.IsNullOrEmpty(discountCode))
            {
                return 0m;
            }

            return DiscountRates.TryGetValue(discountCode, out var rate)
                ? subtotal * rate
                : 0m;
        }
    }

    public class PaymentProcessor : IPaymentProcessor
    {
        private static readonly IReadOnlySet<string> SupportedMethods =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Cash",
                "Card",
                "UPI"
            };

        public bool IsSupported(string paymentMethod)
        {
            return !string.IsNullOrEmpty(paymentMethod) && SupportedMethods.Contains(paymentMethod);
        }

        public string FormatSelectionMessage(string paymentMethod)
        {
            return $"{paymentMethod} payment selected.";
        }
    }

    public class FileOrderHistoryRepository : IOrderHistoryRepository
    {
        private readonly string _filePath;
        private readonly List<string> _entries = new();

        public FileOrderHistoryRepository(string filePath = "order-history.txt")
        {
            _filePath = filePath;
        }

        public void Save(OrderReceipt receipt)
        {
            _entries.Add($"{receipt.OrderId} - {receipt.Customer.Name} - {receipt.FinalAmount}");

            string csvLine =
                $"{receipt.OrderId},{receipt.Customer.Name},{receipt.Customer.Email},{receipt.FinalAmount}{Environment.NewLine}";
            File.AppendAllText(_filePath, csvLine);
        }

        public IReadOnlyList<string> GetAllEntries() => _entries.AsReadOnly();
    }

    public class ConsoleNotificationService : INotificationService
    {
        public void SendOrderConfirmation(string email)
        {
            Console.WriteLine($"Sending confirmation email to {email}");
            Console.WriteLine("Email sent successfully.");
        }
    }

    public class ConsoleOrderReceiptPrinter : IOrderReceiptPrinter
    {
        private const string DoubleDivider = "================================";
        private const string SingleDivider = "--------------------------------";

        public void PrintProcessingHeader()
        {
            Console.WriteLine(DoubleDivider);
            Console.WriteLine("       ORDER PROCESSING");
            Console.WriteLine(DoubleDivider);
        }

        public void PrintValidationError(string errorMessage)
        {
            Console.WriteLine(errorMessage);
        }

        public void PrintPaymentSelection(string paymentMessage)
        {
            Console.WriteLine(paymentMessage);
        }

        public void PrintReceipt(OrderReceipt receipt)
        {
            PrintCustomerSection(receipt);
            PrintItemLines(receipt.Items);
            PrintSummarySection(receipt);
        }

        public void PrintProcessingFooter()
        {
            Console.WriteLine("Order processed successfully.");
            Console.WriteLine(DoubleDivider);
        }

        public void PrintOrderHistory(IReadOnlyList<string> entries)
        {
            Console.WriteLine("ORDER HISTORY");
            foreach (var entry in entries)
            {
                Console.WriteLine(entry);
            }
        }

        private static void PrintCustomerSection(OrderReceipt receipt)
        {
            Console.WriteLine(SingleDivider);
            Console.WriteLine($"Customer: {receipt.Customer.Name}");
            Console.WriteLine($"Email: {receipt.Customer.Email}");
            Console.WriteLine($"Address: {receipt.Customer.Address}");
            Console.WriteLine($"Payment: {receipt.PaymentMethod}");
            Console.WriteLine(SingleDivider);
        }

        private static void PrintItemLines(IReadOnlyList<OrderItem> items)
        {
            foreach (var item in items)
            {
                Console.WriteLine($"{item.ProductName} | {item.Quantity} | {item.Price} | {item.LineTotal}");
            }
        }

        private static void PrintSummarySection(OrderReceipt receipt)
        {
            Console.WriteLine(SingleDivider);
            Console.WriteLine($"Subtotal: {receipt.Subtotal}");
            Console.WriteLine($"Discount: {receipt.Discount}");
            Console.WriteLine($"Final Amount: {receipt.FinalAmount}");
            Console.WriteLine($"Order ID: {receipt.OrderId}");
        }
    }

    public class OrderProcessor
    {
        private readonly IOrderValidator _validator;
        private readonly IDiscountCalculator _discountCalculator;
        private readonly IPaymentProcessor _paymentProcessor;
        private readonly IOrderHistoryRepository _historyRepository;
        private readonly INotificationService _notificationService;
        private readonly IOrderReceiptPrinter _receiptPrinter;

        public OrderProcessor()
            : this(
                new PaymentProcessor(),
                new DiscountCalculator(),
                new FileOrderHistoryRepository(),
                new ConsoleNotificationService(),
                new ConsoleOrderReceiptPrinter())
        {
        }

        public OrderProcessor(
            IPaymentProcessor paymentProcessor,
            IDiscountCalculator discountCalculator,
            IOrderHistoryRepository historyRepository,
            INotificationService notificationService,
            IOrderReceiptPrinter receiptPrinter,
            IOrderValidator? validator = null)
        {
            _paymentProcessor = paymentProcessor;
            _discountCalculator = discountCalculator;
            _historyRepository = historyRepository;
            _notificationService = notificationService;
            _receiptPrinter = receiptPrinter;
            _validator = validator ?? new OrderValidator(paymentProcessor);
        }

        public decimal ProcessOrder(OrderRequest request)
        {
            _receiptPrinter.PrintProcessingHeader();

            var validationResult = _validator.Validate(request);
            if (!validationResult.IsValid)
            {
                _receiptPrinter.PrintValidationError(validationResult.ErrorMessage!);
                return 0m;
            }

            var items = request.Items!;
            var receipt = BuildReceipt(request, items);

            if (request.UpdateInventory)
            {
                DeductInventory(items);
            }

            _receiptPrinter.PrintPaymentSelection(
                _paymentProcessor.FormatSelectionMessage(request.PaymentMethod));
            _receiptPrinter.PrintReceipt(receipt);

            _historyRepository.Save(receipt);

            if (request.SendEmail)
            {
                _notificationService.SendOrderConfirmation(request.Customer.Email);
            }

            _receiptPrinter.PrintProcessingFooter();

            return receipt.FinalAmount;
        }

        public void ShowOrderHistory()
        {
            var entries = _historyRepository.GetAllEntries();
            _receiptPrinter.PrintOrderHistory(entries);
        }

        private OrderReceipt BuildReceipt(OrderRequest request, IReadOnlyList<OrderItem> items)
        {
            decimal subtotal = items.Sum(item => item.LineTotal);
            decimal discount = _discountCalculator.CalculateDiscount(subtotal, request.DiscountCode);
            decimal finalAmount = subtotal - discount;
            string orderId = Guid.NewGuid().ToString();

            return new OrderReceipt(
                OrderId: orderId,
                Customer: request.Customer,
                PaymentMethod: request.PaymentMethod,
                Items: items,
                Subtotal: subtotal,
                Discount: discount,
                FinalAmount: finalAmount);
        }

        private static void DeductInventory(IReadOnlyList<OrderItem> items)
        {
            foreach (var item in items)
            {
                item.DeductStock();
            }
        }
    }

    internal class Program
    {
        private static void Main(string[] args)
        {
            var request = CreateSampleOrderRequest();
            var processor = new OrderProcessor();

            decimal total = processor.ProcessOrder(request);

            Console.WriteLine($"Returned Total: {total}");
            processor.ShowOrderHistory();

            Console.ReadLine();
        }

        private static OrderRequest CreateSampleOrderRequest()
        {
            var items = new List<OrderItem>
            {
                new()
                {
                    ProductName = "Laptop",
                    Price = 50000,
                    Quantity = 1,
                    AvailableStock = 5
                },
                new()
                {
                    ProductName = "Mouse",
                    Price = 1000,
                    Quantity = 2,
                    AvailableStock = 10
                }
            };

            var customer = new CustomerInfo(
                Name: "Rahul",
                Email: "rahul@example.com",
                Address: "Patna, Bihar");

            return new OrderRequest(
                Items: items,
                Customer: customer,
                PaymentMethod: "UPI",
                DiscountCode: "SAVE10",
                SendEmail: true,
                UpdateInventory: true);
        }
    }
}
