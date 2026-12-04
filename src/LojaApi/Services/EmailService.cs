namespace LojaApi.Services;

public interface IEmailService
{
    void Enviar(string para, string assunto, string corpo);
}

public class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _log;

    public EmailService(ILogger<EmailService> log) => _log = log;

    public async void Enviar(string para, string assunto, string corpo)
    {
        await Task.Delay(10); // simula o envio por SMTP
        _log.LogInformation("E-mail enviado para {Para}: {Assunto}", para, assunto);
    }
}
