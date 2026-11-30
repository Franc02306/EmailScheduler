using EmailScheduler.Configuration;
using EmailScheduler.Helpers;
using EmailScheduler.Models;
using System.Data;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace EmailScheduler.Services
{
    public class PendingTravelExpenseService
    {
        private readonly HanaService _hanaService;
        private readonly EmailService _emailService;
        private readonly EmailSettings _emailSettings;

        public PendingTravelExpenseService(HanaService hanaService, EmailService emailService, EmailSettings emailSettings)
        {
            _hanaService = hanaService;
            _emailService = emailService;
            _emailSettings = emailSettings;
        }

        /// <summary>
        /// Obtener las rendiciones pendientes de viáticos desde HANA
        /// </summary>
        public List<PendingTravelExpense> GetPendingExpenses()
        {
            var table = _hanaService.ExecuteQuery("PendingTravelExpenses.sql");
            var expenses = new List<PendingTravelExpense>();
            var culture = CultureInfo.GetCultureInfo("es-PE");

            foreach (DataRow row in table.Rows)
            {
                var expense = new PendingTravelExpense
                {
                    IdSolicitud = row["IDSOLVIATICO"].ToString()?.Trim() ?? string.Empty,
                    NombreUsuario = row["NOMBREUSU"].ToString() ?? string.Empty,
                    CorreoUsuario = row["CORREO"].ToString()?.Trim() ?? string.Empty,
                    FechaFinViaje = row["Fecha Fin Viaje"] is DateTime date ? date : DateTime.TryParse(row["Fecha Fin Viaje"].ToString(), culture, DateTimeStyles.None, out var fecha) ? fecha : null,
                    Destino = row["Destino"].ToString() ?? string.Empty,
                    TotalMontoSolicitado = Convert.ToDecimal(row["Total Monto Solicitado"])
                };

                expenses.Add(expense);
            }

            return expenses;
        }

        /// <summary>
        /// Generar las filas de la tabla HTML
        /// </summary>
        private string GenerateTableRows(IEnumerable<PendingTravelExpense> expenses)
        {
            var html = new StringBuilder();

            foreach (var expense in expenses)
            {
                html.Append($"""
                    <tr>
                        <td style="border: 1px solid #dddddd; padding: 10px; text-align: center;">
                            {WebUtility.HtmlEncode(expense.IdSolicitud)}
                        </td>
                        <td style="border: 1px solid #dddddd; padding: 10px; text-align: center;">
                            {expense.TotalMontoSolicitado.ToString("N2", CultureInfo.GetCultureInfo("es-PE"))}
                        </td>
                    </tr>
                    """);
            }

            return html.ToString();
        }

        /// <summary>
        /// Enviar una notificación por correo segun sus rendiciones pendientes
        /// </summary>
        public async Task<int> ExecuteAsync(bool send = false, string? testRecipient = null)
        {
            var expenses = GetPendingExpenses();

            LogHelper.Info($"Solicitudes pendientes encontradas: {expenses.Count}");

            if (expenses.Count == 0)
            {
                LogHelper.Info("No existen viáticos pendientes de rendición.");
                return 0;
            }

            var groups = expenses.GroupBy(x => x.CorreoUsuario, StringComparer.OrdinalIgnoreCase).OrderBy(x => x.Key).ToList();

            LogHelper.Info($"Destinatarios agrupados: {groups.Count}");

            int sent = 0;
            int failed = 0;
            int consecutiveFailures = 0;
            int processed = 0;

            if (_emailSettings.MaxConsecutiveFailures <= 0)
                throw new InvalidOperationException("El límite de errores consecutivos debe ser mayor que cero.");

            var targetGroups = (testRecipient != null ? groups.Take(1) : groups).ToList();

            foreach (var group in targetGroups)
            {
                processed++;

                try
                {
                    if (!MailAddress.TryCreate(group.Key, out _))
                        throw new InvalidOperationException("El usuario no tiene un correo válido.");

                    var requests = group.GroupBy(x => x.IdSolicitud, StringComparer.OrdinalIgnoreCase).Select(x =>
                    {
                        if (string.IsNullOrWhiteSpace(x.Key) || x.Select(r => r.TotalMontoSolicitado).Distinct().Count() > 1)
                            throw new InvalidOperationException($"Solicitud inválida o con montos inconsistentes: {x.Key}");

                        return x.First();
                    }).ToList();

                    var user = requests.First();

                    var html = TemplateHelper.LoadTemplate("NotificationEmail.html",
                        new Dictionary<string, string>
                        {
                            ["NOMBREUSU"] = user.NombreUsuario,
                            ["CANTIDAD_RENDICIONES"] = requests.Count.ToString()
                        },
                        new Dictionary<string, string>
                        {
                            ["DETALLE_RENDICIONES"] = GenerateTableRows(requests)
                        });

                    var email = new EmailMessage
                    {
                        To = new() { testRecipient ?? user.CorreoUsuario },
                        Subject = "Viáticos pendientes de rendición",
                        HtmlBody = html,
                        IsHighPriority = true
                    };

                    if (send || testRecipient != null)
                    {
                        await _emailService.SendAsync(email);
                        sent++;
                        consecutiveFailures = 0;

                        LogHelper.Info($"Correo enviado a {email.To[0]} | Solicitudes: {requests.Count}");
                    }
                    else
                    {
                        LogHelper.Info($"Simulación: {user.CorreoUsuario} | Solicitudes: {requests.Count}");
                    }
                }
                catch (EmailSendException ex)
                {
                    failed++;

                    LogHelper.Error($"Error procesando {group.Key}: {ex.Message}");

                    consecutiveFailures = ex.IsInfrastructureError ? consecutiveFailures + 1 : 0;

                    if (ex.StopBatch || consecutiveFailures >= _emailSettings.MaxConsecutiveFailures)
                    {
                        LogHelper.Error("Proceso detenido por una falla general del servicio SMTP.");
                        break;
                    }
                }
                catch (Exception ex)
                {
                    failed++;
                    consecutiveFailures = 0;

                    LogHelper.Error($"Error procesando {group.Key}: {ex.Message}");
                }
            }

            int skipped = targetGroups.Count - processed;

            LogHelper.Info($"Resumen: {sent} correos enviados | {failed} errores | {skipped} destinatarios sin procesar.");

            return failed;
        }
    }
}
