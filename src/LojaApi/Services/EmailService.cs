namespace LojaApi.Services;

public interface IEmailService
{
    Task EnviarAsync(string para, string assunto, string corpo, CancellationToken ct = default);
}

public class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _log;

    public EmailService(ILogger<EmailService> log) => _log = log;

    public async Task EnviarAsync(string para, string assunto, string corpo, CancellationToken ct = default)
    {
        await Task.Delay(10, ct); // simula o envio por SMTP
        _log.LogInformation("E-mail enviado para {Para}: {Assunto}", para, assunto);
    }
}
