using GestionTalonarios.Core.DTOs;

namespace GestionTalonarios.Core.Interfaces
{
    public interface IExportService
    {
        Task<bool> ExportFinancialReportToExcelAsync(FinancialSummaryDto data, string filePath);
        Task<bool> ExportCommissionReportToExcelAsync(List<SellerCommissionDto> commissions, string filePath);
    }
}