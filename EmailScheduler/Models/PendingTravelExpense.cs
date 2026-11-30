namespace EmailScheduler.Models
{
    public class PendingTravelExpense
    {
        public string IdSolicitud { get; set; } = string.Empty;
        public string NombreUsuario { get; set; } = string.Empty;
        public string CorreoUsuario { get; set; } = string.Empty;
        public DateTime? FechaFinViaje { get; set; }
        public string Destino { get; set; } = string.Empty;
        public decimal TotalMontoSolicitado { get; set; }
    }
}
