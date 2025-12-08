using System;
using System.Collections.Generic;
using System.Linq;
using BookStoreApp.Models;
using BookStoreApp.Data.Repositories;
using BookStoreApp.Data.Context;

namespace BookStoreApp.Business.Services
{
    /// <summary>
    /// Service for generating sales reports, inventory analysis, and profit tracking.
    /// Provides data for the ReportsForm UI.
    /// </summary>
    public class ReportingService
    {
        private readonly OrderRepository _orderRepository;
        private readonly ProductRepository _productRepository;
        private readonly UserRepository _userRepository;

        public ReportingService(
            OrderRepository orderRepository,
            ProductRepository productRepository,
            UserRepository userRepository)
        {
            _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        }

        /// <summary>
        /// Gets daily sales summary for a specific date range.
        /// Returns aggregated metrics: orders count, total revenue, profit, average discount
        /// </summary>
        public DailySalesSummary GetDailySalesSummary(DateTime startDate, DateTime endDate, int? userId = null)
        {
            var orders = _orderRepository.GetByDateRange(startDate, endDate, userId);
            
            var summary = new DailySalesSummary
            {
                StartDate = startDate,
                EndDate = endDate,
                TotalOrders = orders.Count,
                TotalRevenue = 0,
                TotalProfit = 0,
                TotalCost = 0,
                AverageOrderValue = 0,
                AverageProfitPercentage = 0,
                TotalItemsSold = 0,
                TotalLossSales = 0,
                TotalBelowTargetSales = 0,
                AverageDiscountPercent = 0
            };

            if (orders.Count == 0)
                return summary;

            foreach (var order in orders)
            {
                summary.TotalRevenue += order.TotalAmount;
                summary.TotalProfit += order.ActualProfit;
                summary.TotalItemsSold += (int)(order.Items?.Sum(x => x.Quantity) ?? 0);
                summary.AverageDiscountPercent += order.AverageDiscountPercent;

                // Count loss sales
                if (order.Items != null)
                {
                    summary.TotalLossSales += order.Items.Count(x => x.IsLossSale);
                    summary.TotalBelowTargetSales += order.Items.Count(x => x.IsBelowTargetProfit && !x.IsLossSale);

                    // Calculate total cost
                    foreach (var item in order.Items)
                    {
                        summary.TotalCost += item.MRP - (item.MRP * item.DiscountPercent / 100) - item.ProfitLine;
                    }
                }
            }

            summary.AverageOrderValue = summary.TotalOrders > 0 ? summary.TotalRevenue / summary.TotalOrders : 0;
            summary.AverageProfitPercentage = summary.TotalRevenue > 0 ? (summary.TotalProfit / summary.TotalRevenue) * 100 : 0;
            summary.AverageDiscountPercent = summary.TotalOrders > 0 ? summary.AverageDiscountPercent / summary.TotalOrders : 0;

            return summary;
        }

        /// <summary>
        /// Gets breakdown of sales by salesperson (user) for a date range.
        /// Shows each salesman's performance metrics.
        /// </summary>
        public List<SalesmanReport> GetSalesmanReport(DateTime startDate, DateTime endDate)
        {
            var orders = _orderRepository.GetByDateRange(startDate, endDate);
            var allUsers = _userRepository.GetAll();
            var salesmen = allUsers.Where(u => u.Role == UserRole.Salesman).ToList();
            
            var salesmanReports = new List<SalesmanReport>();

            foreach (var salesman in salesmen)
            {
                var salesmanOrders = orders.Where(o => o.UserId == salesman.Id).ToList();
                
                var report = new SalesmanReport
                {
                    UserId = salesman.Id,
                    Username = salesman.Username,
                    TotalOrders = salesmanOrders.Count,
                    TotalRevenue = salesmanOrders.Sum(o => o.TotalAmount),
                    TotalProfit = salesmanOrders.Sum(o => o.ActualProfit),
                    AverageOrderValue = salesmanOrders.Count > 0 ? salesmanOrders.Average(o => o.TotalAmount) : 0,
                    AverageProfitPerOrder = salesmanOrders.Count > 0 ? salesmanOrders.Sum(o => o.ActualProfit) / salesmanOrders.Count : 0,
                    AverageProfitPercentage = salesmanOrders.Sum(o => o.TotalAmount) > 0 
                        ? (salesmanOrders.Sum(o => o.ActualProfit) / salesmanOrders.Sum(o => o.TotalAmount)) * 100 
                        : 0,
                    LossSalesCount = salesmanOrders.SelectMany(o => o.Items ?? new List<OrderItem>()).Count(oi => oi.IsLossSale),
                    BelowTargetSalesCount = salesmanOrders.SelectMany(o => o.Items ?? new List<OrderItem>())
                        .Count(oi => oi.IsBelowTargetProfit && !oi.IsLossSale)
                };

                salesmanReports.Add(report);
            }

            return salesmanReports.OrderByDescending(r => r.TotalRevenue).ToList();
        }

        /// <summary>
        /// Gets inventory/stock report showing current levels, movements, and alerts.
        /// </summary>
        public List<StockReport> GetStockReport()
        {
            var products = _productRepository.GetAll();
            var lowStockProducts = products.Where(p => p.StockLevel <= p.ReorderPoint).ToList();
            
            var stockReports = new List<StockReport>();

            foreach (var product in products)
            {
                var isLowStock = lowStockProducts.Any(p => p.Id == product.Id);
                
                var report = new StockReport
                {
                    ProductId = product.Id,
                    ISBN = product.ISBN,
                    Title = product.Title,
                    Author = product.Author,
                    CurrentStock = product.StockLevel,
                    ReorderPoint = product.ReorderPoint,
                    IsLowStock = isLowStock,
                    StockValue = product.StockLevel * product.PublisherCost,
                    MRP = product.MRP,
                    PublisherCost = product.PublisherCost,
                    DefaultDiscountPercent = product.DefaultDiscountPercent,
                    ProfitTarget = product.ProfitTarget
                };

                stockReports.Add(report);
            }

            return stockReports.OrderBy(r => r.CurrentStock).ToList();
        }

        /// <summary>
        /// Gets product-wise sales analysis showing which books sold most, fastest movers, profit contribution.
        /// </summary>
        public List<ProductSalesAnalysis> GetProductSalesAnalysis(DateTime startDate, DateTime endDate)
        {
            var orders = _orderRepository.GetByDateRange(startDate, endDate);
            var products = _productRepository.GetAll();
            
            var analysisReports = new List<ProductSalesAnalysis>();

            foreach (var product in products)
            {
                var salesItems = orders
                    .SelectMany(o => o.Items ?? new List<OrderItem>())
                    .Where(oi => oi.ProductId == product.Id)
                    .ToList();

                if (salesItems.Count == 0)
                    continue;

                var analysis = new ProductSalesAnalysis
                {
                    ProductId = product.Id,
                    ISBN = product.ISBN,
                    Title = product.Title,
                    Author = product.Author,
                    UnitsSold = (int)salesItems.Sum(oi => oi.Quantity),
                    TotalRevenue = salesItems.Sum(oi => oi.LineTotal),
                    TotalProfit = salesItems.Sum(oi => oi.ProfitLine),
                    OrdersContaining = orders.Count(o => o.Items?.Any(oi => oi.ProductId == product.Id) ?? false),
                    AverageDiscountPercent = salesItems.Average(oi => oi.DiscountPercent),
                    ProfitMarginPercent = (salesItems.Sum(oi => oi.LineTotal) > 0)
                        ? (salesItems.Sum(oi => oi.ProfitLine) / salesItems.Sum(oi => oi.LineTotal)) * 100
                        : 0,
                    LossSalesCount = salesItems.Count(oi => oi.IsLossSale),
                    BelowTargetCount = salesItems.Count(oi => oi.IsBelowTargetProfit && !oi.IsLossSale)
                };

                analysisReports.Add(analysis);
            }

            return analysisReports.OrderByDescending(r => r.TotalProfit).ToList();
        }

        /// <summary>
        /// Gets profit vs target analysis. Compares actual profit against profit targets.
        /// </summary>
        public ProfitAnalysis GetProfitAnalysis(DateTime startDate, DateTime endDate)
        {
            var orders = _orderRepository.GetByDateRange(startDate, endDate);
            var allOrderItems = orders.SelectMany(o => o.Items ?? new List<OrderItem>()).ToList();
            var totalTargetProfit = orders.Sum(o => o.TargetProfit);
            var totalRevenue = orders.Sum(o => o.TotalAmount);

            var analysis = new ProfitAnalysis
            {
                StartDate = startDate,
                EndDate = endDate,
                TotalActualProfit = orders.Sum(o => o.ActualProfit),
                TotalTargetProfit = totalTargetProfit,
                TotalRevenue = totalRevenue,
                ActualProfitMargin = totalRevenue > 0
                    ? (orders.Sum(o => o.ActualProfit) / totalRevenue) * 100
                    : 0,
                TargetProfitMargin = totalTargetProfit > 0
                    ? (totalTargetProfit / totalRevenue) * 100
                    : 0,
                LossSalesItems = allOrderItems.Count(oi => oi.IsLossSale),
                BelowTargetItems = allOrderItems.Count(oi => oi.IsBelowTargetProfit && !oi.IsLossSale),
                OnTargetItems = allOrderItems.Count(oi => !oi.IsLossSale && !oi.IsBelowTargetProfit),
                AverageDiscountPercent = allOrderItems.Count > 0 ? allOrderItems.Average(oi => oi.DiscountPercent) : 0
            };

            return analysis;
        }

        /// <summary>
        /// Gets discount usage analysis - shows patterns of discount application.
        /// </summary>
        public DiscountAnalysis GetDiscountAnalysis(DateTime startDate, DateTime endDate)
        {
            var orders = _orderRepository.GetByDateRange(startDate, endDate);
            var allOrderItems = orders.SelectMany(o => o.Items ?? new List<OrderItem>()).ToList();

            var analysis = new DiscountAnalysis
            {
                StartDate = startDate,
                EndDate = endDate,
                TotalItemsWithDiscount = allOrderItems.Count(oi => oi.DiscountPercent > 0),
                TotalItemsNoDiscount = allOrderItems.Count(oi => oi.DiscountPercent == 0),
                AverageDiscountPercent = allOrderItems.Count > 0 ? allOrderItems.Average(oi => oi.DiscountPercent) : 0,
                MaxDiscountGiven = allOrderItems.Count > 0 ? allOrderItems.Max(oi => oi.DiscountPercent) : 0,
                TotalRevenueImpact = allOrderItems.Sum(oi => 
                    (oi.MRP * oi.Quantity) - oi.LineTotal)
            };

            return analysis;
        }

        /// <summary>
        /// Gets low stock alert - products that need reordering.
        /// </summary>
        public List<StockAlert> GetLowStockAlerts()
        {
            var products = _productRepository.GetAll();
            var lowStockProducts = products.Where(p => p.StockLevel <= p.ReorderPoint).ToList();
            
            return lowStockProducts.Select(p => new StockAlert
            {
                ProductId = p.Id,
                ISBN = p.ISBN,
                Title = p.Title,
                CurrentStock = p.StockLevel,
                ReorderPoint = p.ReorderPoint,
                UnitsNeeded = p.ReorderPoint - p.StockLevel,
                EstimatedReorderCost = (p.ReorderPoint - p.StockLevel) * p.PublisherCost
            }).ToList();
        }
    }

    // ============= Report Data Models =============

    /// <summary>
    /// Daily sales summary metrics
    /// </summary>
    public class DailySalesSummary
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalProfit { get; set; }
        public decimal TotalCost { get; set; }
        public decimal AverageOrderValue { get; set; }
        public decimal AverageProfitPercentage { get; set; }
        public int TotalItemsSold { get; set; }
        public int TotalLossSales { get; set; }
        public int TotalBelowTargetSales { get; set; }
        public decimal AverageDiscountPercent { get; set; }
    }

    /// <summary>
    /// Per-salesman performance metrics
    /// </summary>
    public class SalesmanReport
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalProfit { get; set; }
        public decimal AverageOrderValue { get; set; }
        public decimal AverageProfitPerOrder { get; set; }
        public decimal AverageProfitPercentage { get; set; }
        public int LossSalesCount { get; set; }
        public int BelowTargetSalesCount { get; set; }
    }

    /// <summary>
    /// Stock/inventory report
    /// </summary>
    public class StockReport
    {
        public int ProductId { get; set; }
        public string ISBN { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public int CurrentStock { get; set; }
        public int ReorderPoint { get; set; }
        public bool IsLowStock { get; set; }
        public decimal StockValue { get; set; }
        public decimal MRP { get; set; }
        public decimal PublisherCost { get; set; }
        public decimal DefaultDiscountPercent { get; set; }
        public decimal? ProfitTarget { get; set; }
    }

    /// <summary>
    /// Product-wise sales analysis
    /// </summary>
    public class ProductSalesAnalysis
    {
        public int ProductId { get; set; }
        public string ISBN { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public int UnitsSold { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalProfit { get; set; }
        public int OrdersContaining { get; set; }
        public decimal AverageDiscountPercent { get; set; }
        public decimal ProfitMarginPercent { get; set; }
        public int LossSalesCount { get; set; }
        public int BelowTargetCount { get; set; }
    }

    /// <summary>
    /// Profit vs target analysis
    /// </summary>
    public class ProfitAnalysis
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal TotalActualProfit { get; set; }
        public decimal TotalTargetProfit { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal ActualProfitMargin { get; set; }
        public decimal TargetProfitMargin { get; set; }
        public int LossSalesItems { get; set; }
        public int BelowTargetItems { get; set; }
        public int OnTargetItems { get; set; }
        public decimal AverageDiscountPercent { get; set; }
    }

    /// <summary>
    /// Discount usage analysis
    /// </summary>
    public class DiscountAnalysis
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalItemsWithDiscount { get; set; }
        public int TotalItemsNoDiscount { get; set; }
        public decimal AverageDiscountPercent { get; set; }
        public decimal MaxDiscountGiven { get; set; }
        public decimal TotalRevenueImpact { get; set; }
    }

    /// <summary>
    /// Low stock alert for products needing reorder
    /// </summary>
    public class StockAlert
    {
        public int ProductId { get; set; }
        public string ISBN { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int CurrentStock { get; set; }
        public int ReorderPoint { get; set; }
        public int UnitsNeeded { get; set; }
        public decimal EstimatedReorderCost { get; set; }
    }
}
