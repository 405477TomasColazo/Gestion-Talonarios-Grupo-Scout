using OfficeOpenXml;
using OfficeOpenXml.Style;
using GestionTalonarios.Core.DTOs;
using GestionTalonarios.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace GestionTalonarios.Core.Services
{
    public class ExportService : IExportService
    {
        private readonly ILogger<ExportService> _logger;

        public ExportService(ILogger<ExportService> logger)
        {
            _logger = logger;
        }

        public async Task<bool> ExportFinancialReportToExcelAsync(FinancialSummaryDto data, string filePath)
        {
            try
            {
                _logger.LogInformation($"Iniciando exportación de reporte financiero a: {filePath}");

                // Validar que el directorio existe
                var directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    _logger.LogInformation($"Creando directorio: {directory}");
                    Directory.CreateDirectory(directory);
                }

                // Verificar permisos de escritura
                await TestWritePermissions(filePath);

                using var package = new ExcelPackage();
                
                // Crear hoja de resumen
                var summarySheet = package.Workbook.Worksheets.Add("Resumen Financiero");
                await CreateFinancialSummarySheet(summarySheet, data);

                // Crear hoja de detalles de comisiones (si hay datos)
                if (data.SellerCommissions != null && data.SellerCommissions.Any())
                {
                    var detailSheet = package.Workbook.Worksheets.Add("Detalle Comisiones");
                    await CreateCommissionDetailSheet(detailSheet, data.SellerCommissions);
                }

                // Guardar archivo
                var fileInfo = new FileInfo(filePath);
                await package.SaveAsAsync(fileInfo);
                
                _logger.LogInformation($"Exportación completada exitosamente. Archivo: {filePath}, Tamaño: {fileInfo.Length} bytes");
                return true;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, $"Error de permisos al exportar a {filePath}");
                throw new InvalidOperationException($"No se tienen permisos para escribir en la ubicación seleccionada:\n{filePath}\n\nVerifique que:\n- La carpeta existe\n- No está abierto el archivo en Excel\n- Tiene permisos de escritura", ex);
            }
            catch (DirectoryNotFoundException ex)
            {
                _logger.LogError(ex, $"Directorio no encontrado: {filePath}");
                throw new InvalidOperationException($"El directorio no existe:\n{Path.GetDirectoryName(filePath)}", ex);
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, $"Error de E/S al exportar a {filePath}");
                throw new InvalidOperationException($"Error al escribir el archivo:\n{ex.Message}\n\nVerifique que:\n- El archivo no esté abierto en otra aplicación\n- Hay suficiente espacio en disco\n- El nombre del archivo es válido", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error inesperado al exportar reporte financiero a {filePath}");
                throw new InvalidOperationException($"Error inesperado durante la exportación:\n{ex.Message}", ex);
            }
        }

        public async Task<bool> ExportCommissionReportToExcelAsync(List<SellerCommissionDto> commissions, string filePath)
        {
            try
            {
                _logger.LogInformation($"Iniciando exportación de reporte de comisiones a: {filePath}");

                // Validar que el directorio existe
                var directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    _logger.LogInformation($"Creando directorio: {directory}");
                    Directory.CreateDirectory(directory);
                }

                // Verificar permisos de escritura
                await TestWritePermissions(filePath);

                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Comisiones");
                
                await CreateCommissionDetailSheet(worksheet, commissions);

                // Guardar archivo
                var fileInfo = new FileInfo(filePath);
                await package.SaveAsAsync(fileInfo);
                
                _logger.LogInformation($"Exportación de comisiones completada exitosamente. Archivo: {filePath}, Tamaño: {fileInfo.Length} bytes");
                return true;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, $"Error de permisos al exportar a {filePath}");
                throw new InvalidOperationException($"No se tienen permisos para escribir en la ubicación seleccionada:\n{filePath}\n\nVerifique que:\n- La carpeta existe\n- No está abierto el archivo en Excel\n- Tiene permisos de escritura", ex);
            }
            catch (DirectoryNotFoundException ex)
            {
                _logger.LogError(ex, $"Directorio no encontrado: {filePath}");
                throw new InvalidOperationException($"El directorio no existe:\n{Path.GetDirectoryName(filePath)}", ex);
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, $"Error de E/S al exportar a {filePath}");
                throw new InvalidOperationException($"Error al escribir el archivo:\n{ex.Message}\n\nVerifique que:\n- El archivo no esté abierto en otra aplicación\n- Hay suficiente espacio en disco\n- El nombre del archivo es válido", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error inesperado al exportar reporte de comisiones a {filePath}");
                throw new InvalidOperationException($"Error inesperado durante la exportación:\n{ex.Message}", ex);
            }
        }

        private async Task CreateFinancialSummarySheet(ExcelWorksheet worksheet, FinancialSummaryDto data)
        {
            // Configurar título
            worksheet.Cells["A1"].Value = "REPORTE FINANCIERO - GESTIÓN TALONARIOS";
            worksheet.Cells["A1:G1"].Merge = true;
            worksheet.Cells["A1"].Style.Font.Size = 16;
            worksheet.Cells["A1"].Style.Font.Bold = true;
            worksheet.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            // Título con formato básico (sin color de fondo por compatibilidad)

            // Fecha de generación
            worksheet.Cells["A2"].Value = $"Generado el: {DateTime.Now:dd/MM/yyyy HH:mm}";
            worksheet.Cells["A2:G2"].Merge = true;
            worksheet.Cells["A2"].Style.Font.Italic = true;
            worksheet.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            int row = 4;

            // Sección: Resumen de Ventas
            worksheet.Cells[row, 1].Value = "RESUMEN DE VENTAS";
            worksheet.Cells[row, 1].Style.Font.Size = 14;
            worksheet.Cells[row, 1].Style.Font.Bold = true;
            // Sección con formato básico (sin color de fondo por compatibilidad)
            worksheet.Cells[row, 1, row, 3].Merge = true;
            row += 2;

            // Datos de ventas
            worksheet.Cells[row, 1].Value = "Total Porciones Vendidas:";
            worksheet.Cells[row, 2].Value = data.TotalPortionsSold;
            worksheet.Cells[row, 1].Style.Font.Bold = true;
            row++;


            worksheet.Cells[row, 1].Value = "Ingresos Totales:";
            worksheet.Cells[row, 2].Value = data.TotalRevenue;
            worksheet.Cells[row, 2].Style.Numberformat.Format = "$#,##0.00";
            worksheet.Cells[row, 1].Style.Font.Bold = true;
            worksheet.Cells[row, 2].Style.Font.Bold = true;
            row += 2;

            // Sección: Estado de Pagos
            worksheet.Cells[row, 1].Value = "ESTADO DE PAGOS";
            worksheet.Cells[row, 1].Style.Font.Size = 14;
            worksheet.Cells[row, 1].Style.Font.Bold = true;
            // Sección con formato básico (sin color de fondo por compatibilidad)
            worksheet.Cells[row, 1, row, 3].Merge = true;
            row += 2;

            worksheet.Cells[row, 1].Value = "Porciones Pagadas:";
            worksheet.Cells[row, 2].Value = data.TotalPortionsPaid;
            worksheet.Cells[row, 1].Style.Font.Bold = true;
            row++;

            worksheet.Cells[row, 1].Value = "Pagos Pendientes:";
            worksheet.Cells[row, 2].Value = data.PendingPayments;
            worksheet.Cells[row, 2].Style.Numberformat.Format = "$#,##0.00";
            worksheet.Cells[row, 1].Style.Font.Bold = true;
            worksheet.Cells[row, 2].Style.Font.Bold = true;
            row += 2;

            // Sección: Estado de Entregas
            worksheet.Cells[row, 1].Value = "ESTADO DE ENTREGAS";
            worksheet.Cells[row, 1].Style.Font.Size = 14;
            worksheet.Cells[row, 1].Style.Font.Bold = true;
            // Sección con formato básico (sin color de fondo por compatibilidad)
            worksheet.Cells[row, 1, row, 3].Merge = true;
            row += 2;

            worksheet.Cells[row, 1].Value = "Porciones Entregadas:";
            worksheet.Cells[row, 2].Value = data.TotalPortionsDelivered;
            worksheet.Cells[row, 1].Style.Font.Bold = true;
            row++;

            // Sección: Comisiones
            if (data.TotalCommissions > 0)
            {
                row += 2;
                worksheet.Cells[row, 1].Value = "COMISIONES";
                worksheet.Cells[row, 1].Style.Font.Size = 14;
                worksheet.Cells[row, 1].Style.Font.Bold = true;
                // Sección con formato básico (sin color de fondo por compatibilidad)
                worksheet.Cells[row, 1, row, 3].Merge = true;
                row += 2;

                worksheet.Cells[row, 1].Value = "Total Comisiones:";
                worksheet.Cells[row, 2].Value = data.TotalCommissions;
                worksheet.Cells[row, 2].Style.Numberformat.Format = "$#,##0.00";
                worksheet.Cells[row, 1].Style.Font.Bold = true;
                worksheet.Cells[row, 2].Style.Font.Bold = true;
                row++;

                worksheet.Cells[row, 1].Value = "Vendedores Activos:";
                worksheet.Cells[row, 2].Value = data.SellerCommissions?.Count ?? 0;
                worksheet.Cells[row, 1].Style.Font.Bold = true;
                row++;

                worksheet.Cells[row, 1].Value = "Ganancia del Grupo:";
                worksheet.Cells[row, 2].Value = data.GroupProfit;
                worksheet.Cells[row, 2].Style.Numberformat.Format = "$#,##0.00";
                worksheet.Cells[row, 1].Style.Font.Bold = true;
                worksheet.Cells[row, 2].Style.Font.Bold = true;
            }

            // Ajustar ancho de columnas
            worksheet.Column(1).AutoFit();
            worksheet.Column(2).AutoFit();
            worksheet.Column(3).AutoFit();

            // Agregar bordes
            var dataRange = worksheet.Cells[1, 1, row, 3];
            dataRange.Style.Border.Top.Style = ExcelBorderStyle.Thin;
            dataRange.Style.Border.Left.Style = ExcelBorderStyle.Thin;
            dataRange.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            dataRange.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;

            await Task.CompletedTask;
        }

        private async Task CreateCommissionDetailSheet(ExcelWorksheet worksheet, List<SellerCommissionDto> commissions)
        {
            // Configurar título
            worksheet.Cells["A1"].Value = "DETALLE DE COMISIONES POR VENDEDOR";
            worksheet.Cells["A1:F1"].Merge = true;
            worksheet.Cells["A1"].Style.Font.Size = 16;
            worksheet.Cells["A1"].Style.Font.Bold = true;
            worksheet.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            // Título con formato básico (sin color de fondo por compatibilidad)

            // Fecha de generación
            worksheet.Cells["A2"].Value = $"Generado el: {DateTime.Now:dd/MM/yyyy HH:mm}";
            worksheet.Cells["A2:F2"].Merge = true;
            worksheet.Cells["A2"].Style.Font.Italic = true;
            worksheet.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            // Headers
            int row = 4;
            worksheet.Cells[row, 1].Value = "Vendedor";
            worksheet.Cells[row, 2].Value = "Sección";
            worksheet.Cells[row, 3].Value = "Porciones Vendidas";
            worksheet.Cells[row, 4].Value = "Ventas Totales";
            worksheet.Cells[row, 5].Value = "Comisión";
            worksheet.Cells[row, 6].Value = "Ganancia Grupo";

            // Estilo de headers
            var headerRange = worksheet.Cells[row, 1, row, 6];
            headerRange.Style.Font.Bold = true;
            // Header con formato básico (sin color de fondo por compatibilidad)
            headerRange.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            row++;

            // Datos de comisiones ordenados por sección scout y luego alfabéticamente
            foreach (var commission in commissions.OrderBy(GetSectionPriority).ThenBy(c => c.SellerName))
            {
                worksheet.Cells[row, 1].Value = commission.SellerName;
                worksheet.Cells[row, 2].Value = commission.SellerSection;
                worksheet.Cells[row, 3].Value = commission.TotalPortionsSold;
                worksheet.Cells[row, 4].Value = commission.TotalSales;
                worksheet.Cells[row, 5].Value = commission.TotalCommission;
                worksheet.Cells[row, 6].Value = commission.GroupProfit;

                // Formato de moneda
                worksheet.Cells[row, 4].Style.Numberformat.Format = "$#,##0.00";
                worksheet.Cells[row, 5].Style.Numberformat.Format = "$#,##0.00";
                worksheet.Cells[row, 6].Style.Numberformat.Format = "$#,##0.00";

                row++;
            }

            // Fila de totales
            worksheet.Cells[row, 1].Value = "TOTALES";
            worksheet.Cells[row, 1].Style.Font.Bold = true;
            worksheet.Cells[row, 3].Value = commissions.Sum(c => c.TotalPortionsSold);
            worksheet.Cells[row, 4].Value = commissions.Sum(c => c.TotalSales);
            worksheet.Cells[row, 5].Value = commissions.Sum(c => c.TotalCommission);
            worksheet.Cells[row, 6].Value = commissions.Sum(c => c.GroupProfit);

            // Estilo de fila de totales
            var totalRange = worksheet.Cells[row, 1, row, 6];
            totalRange.Style.Font.Bold = true;
            // Totales con formato básico (sin color de fondo por compatibilidad)

            // Formato de moneda en totales
            worksheet.Cells[row, 4].Style.Numberformat.Format = "$#,##0.00";
            worksheet.Cells[row, 5].Style.Numberformat.Format = "$#,##0.00";
            worksheet.Cells[row, 6].Style.Numberformat.Format = "$#,##0.00";

            // Ajustar ancho de columnas
            worksheet.Column(1).AutoFit();
            worksheet.Column(2).AutoFit();
            worksheet.Column(3).AutoFit();
            worksheet.Column(4).AutoFit();
            worksheet.Column(5).AutoFit();
            worksheet.Column(6).AutoFit();

            // Agregar bordes
            var dataRange = worksheet.Cells[1, 1, row, 6];
            dataRange.Style.Border.Top.Style = ExcelBorderStyle.Thin;
            dataRange.Style.Border.Left.Style = ExcelBorderStyle.Thin;
            dataRange.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            dataRange.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;

            await Task.CompletedTask;
        }

        private int GetSectionPriority(SellerCommissionDto commission)
        {
            var section = commission.SellerSection?.ToLower().Trim() ?? string.Empty;
            
            return section switch
            {
                "manada" => 1,
                "unidad" => 2,
                "caminantes" => 3,
                "rover" => 4,
                "dirigentes" => 5,
                _ => 6 // Otras secciones al final
            };
        }

        private async Task TestWritePermissions(string filePath)
        {
            try
            {
                var directory = Path.GetDirectoryName(filePath);
                if (string.IsNullOrEmpty(directory))
                {
                    directory = Environment.CurrentDirectory;
                }

                // Crear un archivo temporal para probar permisos
                var tempFile = Path.Combine(directory, $"temp_test_{Guid.NewGuid()}.tmp");
                
                // Intentar escribir y eliminar el archivo temporal
                await File.WriteAllTextAsync(tempFile, "test");
                
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }

                _logger.LogDebug($"Permisos de escritura verificados para: {directory}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error al verificar permisos de escritura en: {filePath}");
                throw new UnauthorizedAccessException($"No se pueden verificar los permisos de escritura en la ubicación seleccionada", ex);
            }
        }
    }
}