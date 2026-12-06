namespace AgendaOne.Application.Exceptions;

public sealed class ServicoIndisponivelException(string mensagem) : Exception(mensagem);
