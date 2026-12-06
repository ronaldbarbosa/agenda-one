namespace AgendaOne.Api.Models;

public sealed record ErroValidacaoResponse(
    string Titulo,
    int Status,
    Dictionary<string, string[]> Erros,
    string TraceId
);
