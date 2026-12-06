using AgendaOne.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Identity;

public sealed class AutenticacaoServiceTests
{
    private static Mock<UserManager<AppUser>> CriarUserManagerMock()
    {
        var store = new Mock<IUserStore<AppUser>>();

        return new Mock<UserManager<AppUser>>(
            store.Object,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!);
    }

    public sealed class CriarCredencialAsync
    {
        private readonly Mock<UserManager<AppUser>> _userManager;
        private readonly AutenticacaoService _service;

        public CriarCredencialAsync()
        {
            _userManager = CriarUserManagerMock();
            _service = new AutenticacaoService(_userManager.Object);
        }

        [Fact]
        [Trait("RF", "RF07")]
        [Trait("RegraNegocio", "RN-USU-01")]
        public async Task Deve_lancar_quando_usuarioId_vazio()
        {
            var excecao = await Assert.ThrowsAsync<ArgumentException>(() =>
                _service.CriarCredencialAsync(Guid.Empty, "usuario@teste.com", "Senha@123"));

            Assert.Equal("usuarioId", excecao.ParamName);
            _userManager.Verify(
                m => m.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()),
                Times.Never);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData(null)]
        [Trait("RF", "RF07")]
        [Trait("RegraNegocio", "RN-USU-01")]
        public async Task Deve_lancar_quando_email_invalido(string? email)
        {
            var excecao = await Assert.ThrowsAsync<ArgumentException>(() =>
                _service.CriarCredencialAsync(Guid.NewGuid(), email!, "Senha@123"));

            Assert.Equal("email", excecao.ParamName);
            _userManager.Verify(
                m => m.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()),
                Times.Never);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData(null)]
        [Trait("RF", "RF07")]
        [Trait("RegraNegocio", "RN-USU-01")]
        public async Task Deve_lancar_quando_senha_invalida(string? senha)
        {
            var excecao = await Assert.ThrowsAsync<ArgumentException>(() =>
                _service.CriarCredencialAsync(Guid.NewGuid(), "usuario@teste.com", senha!));

            Assert.Equal("senha", excecao.ParamName);
            _userManager.Verify(
                m => m.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        [Trait("RF", "RF07")]
        public async Task Deve_criar_credencial_com_dados_informados()
        {
            var usuarioId = Guid.NewGuid();
            AppUser? usuarioCriado = null;
            string? senhaInformada = null;

            _userManager
                .Setup(m => m.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()))
                .Callback<AppUser, string>((usuario, senha) =>
                {
                    usuarioCriado = usuario;
                    senhaInformada = senha;
                })
                .ReturnsAsync(IdentityResult.Success);

            await _service.CriarCredencialAsync(usuarioId, "usuario@teste.com", "Senha@123");

            Assert.NotNull(usuarioCriado);
            Assert.Equal(usuarioId, usuarioCriado.Id);
            Assert.Equal("usuario@teste.com", usuarioCriado.UserName);
            Assert.Equal("usuario@teste.com", usuarioCriado.Email);
            Assert.Equal("Senha@123", senhaInformada);
        }

        [Fact]
        [Trait("RF", "RF07")]
        public async Task Deve_lancar_quando_criacao_falha()
        {
            _userManager
                .Setup(m => m.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError { Description = "Senha muito fraca." },
                    new IdentityError { Description = "Email já utilizado." }));

            var excecao = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.CriarCredencialAsync(Guid.NewGuid(), "usuario@teste.com", "123"));

            Assert.Contains("Senha muito fraca.", excecao.Message);
            Assert.Contains("Email já utilizado.", excecao.Message);
        }
    }

    public sealed class AutenticarAsync
    {
        private readonly Mock<UserManager<AppUser>> _userManager;
        private readonly AutenticacaoService _service;

        public AutenticarAsync()
        {
            _userManager = CriarUserManagerMock();
            _service = new AutenticacaoService(_userManager.Object);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData(null)]
        [Trait("RF", "RF08")]
        public async Task Deve_retornar_nulo_quando_email_invalido(string? email)
        {
            var resultado = await _service.AutenticarAsync(email!, "Senha@123");

            Assert.Null(resultado);
            _userManager.Verify(m => m.FindByEmailAsync(It.IsAny<string>()), Times.Never);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData(null)]
        [Trait("RF", "RF08")]
        public async Task Deve_retornar_nulo_quando_senha_invalida(string? senha)
        {
            var resultado = await _service.AutenticarAsync("usuario@teste.com", senha!);

            Assert.Null(resultado);
            _userManager.Verify(m => m.FindByEmailAsync(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        [Trait("RF", "RF08")]
        public async Task Deve_retornar_nulo_quando_usuario_nao_encontrado()
        {
            _userManager
                .Setup(m => m.FindByEmailAsync("usuario@teste.com"))
                .ReturnsAsync((AppUser?)null);

            var resultado = await _service.AutenticarAsync("usuario@teste.com", "Senha@123");

            Assert.Null(resultado);
            _userManager.Verify(
                m => m.CheckPasswordAsync(It.IsAny<AppUser>(), It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        [Trait("RF", "RF08")]
        public async Task Deve_retornar_usuarioId_quando_senha_valida()
        {
            var appUser = new AppUser { Id = Guid.NewGuid(), Email = "usuario@teste.com" };

            _userManager
                .Setup(m => m.FindByEmailAsync("usuario@teste.com"))
                .ReturnsAsync(appUser);
            _userManager
                .Setup(m => m.CheckPasswordAsync(appUser, "Senha@123"))
                .ReturnsAsync(true);

            var resultado = await _service.AutenticarAsync("usuario@teste.com", "Senha@123");

            Assert.Equal(appUser.Id, resultado);
        }

        [Fact]
        [Trait("RF", "RF08")]
        public async Task Deve_retornar_nulo_quando_senha_incorreta()
        {
            var appUser = new AppUser { Id = Guid.NewGuid(), Email = "usuario@teste.com" };

            _userManager
                .Setup(m => m.FindByEmailAsync("usuario@teste.com"))
                .ReturnsAsync(appUser);
            _userManager
                .Setup(m => m.CheckPasswordAsync(appUser, "SenhaErrada"))
                .ReturnsAsync(false);

            var resultado = await _service.AutenticarAsync("usuario@teste.com", "SenhaErrada");

            Assert.Null(resultado);
        }
    }

    public sealed class AlterarSenhaAsync
    {
        private readonly Mock<UserManager<AppUser>> _userManager;
        private readonly AutenticacaoService _service;

        public AlterarSenhaAsync()
        {
            _userManager = CriarUserManagerMock();
            _service = new AutenticacaoService(_userManager.Object);
        }

        [Fact]
        [Trait("RegraNegocio", "RN-USU-04")]
        public async Task Deve_lancar_quando_usuario_nao_encontrado()
        {
            var usuarioId = Guid.NewGuid();

            _userManager
                .Setup(m => m.FindByIdAsync(usuarioId.ToString()))
                .ReturnsAsync((AppUser?)null);

            var excecao = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.AlterarSenhaAsync(usuarioId, "Senha@123", "NovaSenha@123"));

            Assert.Equal("Usuário não encontrado.", excecao.Message);
            _userManager.Verify(
                m => m.ChangePasswordAsync(It.IsAny<AppUser>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        [Trait("RegraNegocio", "RN-USU-04")]
        public async Task Deve_alterar_senha_quando_dados_validos()
        {
            var usuarioId = Guid.NewGuid();
            var appUser = new AppUser { Id = usuarioId, Email = "usuario@teste.com" };

            _userManager
                .Setup(m => m.FindByIdAsync(usuarioId.ToString()))
                .ReturnsAsync(appUser);
            _userManager
                .Setup(m => m.ChangePasswordAsync(appUser, "Senha@123", "NovaSenha@123"))
                .ReturnsAsync(IdentityResult.Success);

            await _service.AlterarSenhaAsync(usuarioId, "Senha@123", "NovaSenha@123");

            _userManager.Verify(
                m => m.ChangePasswordAsync(appUser, "Senha@123", "NovaSenha@123"),
                Times.Once);
        }

        [Fact]
        [Trait("RegraNegocio", "RN-USU-04")]
        public async Task Deve_lancar_quando_alteracao_falha()
        {
            var usuarioId = Guid.NewGuid();
            var appUser = new AppUser { Id = usuarioId, Email = "usuario@teste.com" };

            _userManager
                .Setup(m => m.FindByIdAsync(usuarioId.ToString()))
                .ReturnsAsync(appUser);
            _userManager
                .Setup(m => m.ChangePasswordAsync(appUser, It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError { Description = "Senha atual incorreta." },
                    new IdentityError { Description = "A nova senha deve ser diferente." }));

            var excecao = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.AlterarSenhaAsync(usuarioId, "SenhaErrada", "NovaSenha@123"));

            Assert.Contains("Senha atual incorreta.", excecao.Message);
            Assert.Contains("A nova senha deve ser diferente.", excecao.Message);
        }
    }

    public sealed class AlterarEmailAsync
    {
        private readonly Mock<UserManager<AppUser>> _userManager;
        private readonly AutenticacaoService _service;

        public AlterarEmailAsync()
        {
            _userManager = CriarUserManagerMock();
            _service = new AutenticacaoService(_userManager.Object);
        }

        [Fact]
        public async Task Deve_lancar_quando_usuarioId_vazio()
        {
            var excecao = await Assert.ThrowsAsync<ArgumentException>(() =>
                _service.AlterarEmailAsync(Guid.Empty, "usuario@teste.com"));

            Assert.Equal("usuarioId", excecao.ParamName);
            _userManager.Verify(m => m.FindByIdAsync(It.IsAny<string>()), Times.Never);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData(null)]
        public async Task Deve_lancar_quando_email_invalido(string? email)
        {
            var excecao = await Assert.ThrowsAsync<ArgumentException>(() =>
                _service.AlterarEmailAsync(Guid.NewGuid(), email!));

            Assert.Equal("email", excecao.ParamName);
            _userManager.Verify(m => m.FindByIdAsync(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task Deve_lancar_quando_usuario_nao_encontrado()
        {
            var usuarioId = Guid.NewGuid();

            _userManager
                .Setup(m => m.FindByIdAsync(usuarioId.ToString()))
                .ReturnsAsync((AppUser?)null);

            var excecao = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.AlterarEmailAsync(usuarioId, "novo@teste.com"));

            Assert.Equal("Usuário não encontrado.", excecao.Message);
            _userManager.Verify(m => m.UpdateAsync(It.IsAny<AppUser>()), Times.Never);
        }

        [Fact]
        public async Task Deve_atualizar_email_e_username()
        {
            var usuarioId = Guid.NewGuid();
            var appUser = new AppUser
            {
                Id = usuarioId,
                Email = "antigo@teste.com",
                UserName = "antigo@teste.com"
            };

            _userManager
                .Setup(m => m.FindByIdAsync(usuarioId.ToString()))
                .ReturnsAsync(appUser);
            _userManager
                .Setup(m => m.UpdateAsync(appUser))
                .ReturnsAsync(IdentityResult.Success);

            await _service.AlterarEmailAsync(usuarioId, "novo@teste.com");

            Assert.Equal("novo@teste.com", appUser.Email);
            Assert.Equal("novo@teste.com", appUser.UserName);
            _userManager.Verify(m => m.UpdateAsync(appUser), Times.Once);
        }

        [Fact]
        public async Task Deve_lancar_quando_atualizacao_falha()
        {
            var usuarioId = Guid.NewGuid();
            var appUser = new AppUser { Id = usuarioId, Email = "antigo@teste.com" };

            _userManager
                .Setup(m => m.FindByIdAsync(usuarioId.ToString()))
                .ReturnsAsync(appUser);
            _userManager
                .Setup(m => m.UpdateAsync(appUser))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError { Description = "Email já utilizado." }));

            var excecao = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.AlterarEmailAsync(usuarioId, "usuario@teste.com"));

            Assert.Contains("Email já utilizado.", excecao.Message);
        }
    }
}
