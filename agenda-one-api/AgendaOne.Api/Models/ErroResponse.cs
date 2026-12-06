namespace AgendaOne.Api.Models;

public sealed record ErroResponse(string Titulo, int Status, string Detalhe, string TraceId);
