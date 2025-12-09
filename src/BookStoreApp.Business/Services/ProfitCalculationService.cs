using BookStoreApp.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BookStoreApp.Business.Services;

/// <summary>
/// Service for profit calculations and validation
/// Handles profit target checks and discount validations
/// </summary>
public class ProfitCalculationService
{
    public readonly decimal _globalProfitTargetPercent;

    public ProfitCalculationService(decimal globalProfitTargetPercent = 10)
    {
        _globalProfitTargetPercent = globalProfitTargetPercent;
    }

    /// <summary>
    /// Expose global profit target percent
    /// </summary>
    public decimal GlobalProfitTarget => _globalProfitTargetPercent;

    /// <summary>
    /// Calculate profit for a sale
    /// </summary>
    public ProfitCalculation CalculateProfit(
        decimal mrp,
        decimal publisherCost,
        decimal discountPercent,
        int quantity)
    {
        // Calculate selling price after discount
        decimal sellingPricePerUnit = mrp * (1 - discountPercent / 100);
        decimal profitPerUnit = sellingPricePerUnit - publisherCost;
        decimal profitPercent = publisherCost > 0 
            ? (profitPerUnit / publisherCost) * 100 
            : 0;

        return new ProfitCalculation
        {
            MRP = mrp,
            PublisherCost = publisherCost,
            DiscountPercent = discountPercent,
            SellingPrice = sellingPricePerUnit,
            ProfitPerUnit = profitPerUnit,
            ProfitPercentage = profitPercent,
            IsLossSale = profitPerUnit < 0,
            Quantity = quantity,
            TotalProfit = profitPerUnit * quantity,
            TotalSaleValue = sellingPricePerUnit * quantity
        };
    }

    /// <summary>
    /// Check if profit is below target
    /// </summary>
    public bool IsBelowTargetProfit(
        decimal profitPercentage,
        decimal? productTarget = null)
    {
        decimal targetProfit = productTarget ?? _globalProfitTargetPercent;
        return profitPercentage < targetProfit;
    }

    /// <summary>
    /// Calculate maximum discount allowed to maintain target profit
    /// </summary>
    public decimal GetMaximumDiscountForTargetProfit(
        decimal mrp,
        decimal publisherCost,
        decimal? targetProfitPercent = null)
    {
        decimal target = targetProfitPercent ?? _globalProfitTargetPercent;

        // Profit per unit should be: publisherCost * (target / 100)
        decimal requiredProfit = publisherCost * (target / 100);
        decimal minSellingPrice = publisherCost + requiredProfit;

        // Max discount = ((MRP - Min Selling Price) / MRP) * 100
        if (mrp <= 0) return 0;

        decimal maxDiscount = ((mrp - minSellingPrice) / mrp) * 100;
        return Math.Max(0, maxDiscount);
    }

    /// <summary>
    /// Validate if discount can be given (for role-based checks)
    /// </summary>
    public DiscountValidation ValidateDiscount(
        decimal mrp,
        decimal publisherCost,
        decimal requestedDiscountPercent,
        UserRole role,
        decimal? productTarget = null,
        decimal? managerMaxOverride = null)
    {
        var profitCalc = CalculateProfit(mrp, publisherCost, requestedDiscountPercent, 1);
        var maxAllowedDiscount = GetMaximumDiscountForTargetProfit(mrp, publisherCost, productTarget);

        var validation = new DiscountValidation
        {
            RequestedDiscount = requestedDiscountPercent,
            MaxAllowedDiscount = maxAllowedDiscount,
            IsLossSale = profitCalc.IsLossSale,
            IsBelowTargetProfit = IsBelowTargetProfit(profitCalc.ProfitPercentage, productTarget)
        };

        // Check role-based permissions
        switch (role)
        {
            case UserRole.Salesman:
                validation.IsAllowed = !validation.IsBelowTargetProfit && !validation.IsLossSale;
                validation.DenialReason = validation.IsLossSale
                    ? "Cannot sell at a loss"
                    : validation.IsBelowTargetProfit
                    ? "Cannot sell below profit target"
                    : null;
                break;

            case UserRole.Manager:
                validation.IsAllowed = !validation.IsLossSale;
                if (validation.IsBelowTargetProfit)
                {
                    decimal overrideLimit = managerMaxOverride ?? 5;
                    decimal maxDiscount = maxAllowedDiscount + overrideLimit;
                    validation.IsAllowed = requestedDiscountPercent <= maxDiscount;
                    validation.DenialReason = !validation.IsAllowed
                        ? $"Discount exceeds maximum override limit of {overrideLimit}%"
                        : null;
                }
                break;

            case UserRole.Owner:
            case UserRole.Admin:
                validation.IsAllowed = true;
                validation.RequiresAlert = validation.IsLossSale || validation.IsBelowTargetProfit;
                break;
        }

        return validation;
    }
}

/// <summary>
/// Result of profit calculation
/// </summary>
public class ProfitCalculation
{
    public decimal MRP { get; set; }
    public decimal PublisherCost { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal ProfitPerUnit { get; set; }
    public decimal ProfitPercentage { get; set; }
    public bool IsLossSale { get; set; }
    public int Quantity { get; set; }
    public decimal TotalProfit { get; set; }
    public decimal TotalSaleValue { get; set; }
}

/// <summary>
/// Discount validation result
/// </summary>
public class DiscountValidation
{
    public decimal RequestedDiscount { get; set; }
    public decimal MaxAllowedDiscount { get; set; }
    public bool IsLossSale { get; set; }
    public bool IsBelowTargetProfit { get; set; }
    public bool IsAllowed { get; set; }
    public bool RequiresAlert { get; set; }
    public string? DenialReason { get; set; }
}
