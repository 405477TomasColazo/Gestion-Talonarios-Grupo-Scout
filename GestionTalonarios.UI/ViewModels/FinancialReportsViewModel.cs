using System.Windows;
using System.Windows.Input;
using GestionTalonarios.Core.DTOs;
using GestionTalonarios.Core.Interfaces;
using GestionTalonarios.UI.Helpers;
using GestionTalonarios.UI.Interfaces;
using Microsoft.Extensions.Logging;
using PropertyChanged;
using Microsoft.Win32;

namespace GestionTalonarios.UI.ViewModels
{
    [AddINotifyPropertyChangedInterface]
    public class FinancialReportsViewModel : ViewModelBase
    {
        private readonly ICommissionService _commissionService;
        private readonly IExportService _exportService;
        private readonly INavigationService _navigationService;
        private readonly ILogger<FinancialReportsViewModel> _logger;

        public FinancialReportsViewModel(
            ICommissionService commissionService,
            IExportService exportService,
            INavigationService navigationService,
            ILogger<FinancialReportsViewModel> logger)
        {
            _commissionService = commissionService;
            _exportService = exportService;
            _navigationService = navigationService;
            _logger = logger;

            FinancialSummary = new FinancialSummaryDto();
            StatusMessage = "Listo para cargar datos";

            // Commands
            RefreshCommand = new RelayCommand(async _ => await RefreshDataAsync());
            OpenConfigurationCommand = new RelayCommand(_ => OpenConfiguration());
            ExportReportCommand = new RelayCommand(async _ => await ExportReportAsync());
        }

        #region Properties

        public FinancialSummaryDto FinancialSummary { get; set; }
        public string StatusMessage { get; set; }
        public bool IsLoading { get; set; }

        #endregion

        #region Commands

        public ICommand RefreshCommand { get; }
        public ICommand OpenConfigurationCommand { get; }
        public ICommand ExportReportCommand { get; }

        #endregion

        #region Methods

        public async Task LoadDataAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = "Cargando datos financieros...";

                var summary = await _commissionService.GetFinancialSummaryAsync();
                FinancialSummary = summary;

                StatusMessage = $"Datos cargados correctamente. {summary.SellerCommissions.Count} vendedores encontrados.";
                
                _logger.LogInformation("Datos financieros cargados exitosamente");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar datos financieros");
                StatusMessage = "Error al cargar los datos financieros";
                
                MessageBox.Show(
                    "No se pudieron cargar los datos financieros. Verifique la conexión a la base de datos.",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        public async Task RefreshDataAsync()
        {
            await LoadDataAsync();
        }

        private void OpenConfiguration()
        {
            try
            {
                _navigationService.ShowCommissionConfigWindow();
                // Después de cerrar la configuración, actualizar los datos
                _ = Task.Run(async () => await RefreshDataAsync());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al abrir ventana de configuración");
                MessageBox.Show(
                    "No se pudo abrir la ventana de configuración.",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async Task ExportReportAsync()
        {
            try
            {
                if (FinancialSummary == null)
                {
                    MessageBox.Show(
                        "No hay datos para exportar. Por favor, cargue los datos primero.",
                        "Advertencia",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                // Configurar el diálogo de guardado
                var saveFileDialog = new SaveFileDialog
                {
                    Title = "Exportar Reporte Financiero",
                    Filter = "Archivos Excel (*.xlsx)|*.xlsx",
                    FileName = $"Reporte_Financiero_{DateTime.Now:yyyy-MM-dd_HH-mm}",
                    DefaultExt = "xlsx"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    StatusMessage = "Exportando reporte...";
                    IsLoading = true;

                    // Exportar a Excel
                    await _exportService.ExportFinancialReportToExcelAsync(
                        FinancialSummary, 
                        saveFileDialog.FileName);

                    StatusMessage = "Reporte exportado exitosamente";
                    
                    var result = MessageBox.Show(
                        $"El reporte se exportó correctamente.\n\nArchivo: {saveFileDialog.FileName}\n\n¿Desea abrir el archivo?",
                        "Exportación Exitosa",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Information);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                            {
                                FileName = saveFileDialog.FileName,
                                UseShellExecute = true
                            });
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "No se pudo abrir el archivo exportado");
                            MessageBox.Show(
                                "El archivo se exportó correctamente, pero no se pudo abrir automáticamente.",
                                "Información",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);
                        }
                    }
                }
                else
                {
                    StatusMessage = "Exportación cancelada";
                }
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Error específico al exportar reporte");
                StatusMessage = "Error al exportar reporte";
                
                MessageBox.Show(
                    ex.Message,
                    "Error de Exportación",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al exportar reporte");
                StatusMessage = "Error al exportar reporte";
                
                MessageBox.Show(
                    $"Ocurrió un error inesperado al exportar el reporte:\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        #endregion
    }
}