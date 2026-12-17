using Microsoft.AspNetCore.Identity;

namespace GoldenJM.Components.Account
{
    /// <summary>
    /// Mensagens de erro do ASP.NET Identity em português (senha fraca, e-mail já usado etc.).
    /// Registrada em Program.cs com AddErrorDescriber.
    /// SEGURANÇA: as mensagens não confirmam nem negam a existência de contas além do que o
    /// Identity já faz (as telas de login e "esqueci a senha" nunca revelam se o e-mail existe).
    /// </summary>
    public class IdentityErrorDescriberPtBr : IdentityErrorDescriber
    {
        public override IdentityError DefaultError() =>
            Erro(nameof(DefaultError), "Ocorreu um erro desconhecido.");

        public override IdentityError ConcurrencyFailure() =>
            Erro(nameof(ConcurrencyFailure), "Os dados foram alterados por outra pessoa. Recarregue a página e tente de novo.");

        public override IdentityError PasswordMismatch() =>
            Erro(nameof(PasswordMismatch), "Senha incorreta.");

        public override IdentityError InvalidToken() =>
            Erro(nameof(InvalidToken), "O link ou código é inválido ou expirou.");

        public override IdentityError RecoveryCodeRedemptionFailed() =>
            Erro(nameof(RecoveryCodeRedemptionFailed), "Código de recuperação inválido.");

        public override IdentityError LoginAlreadyAssociated() =>
            Erro(nameof(LoginAlreadyAssociated), "Este login externo já está vinculado a outra conta.");

        public override IdentityError InvalidUserName(string? userName) =>
            Erro(nameof(InvalidUserName), $"O nome de usuário '{userName}' é inválido: use apenas letras e números.");

        public override IdentityError InvalidEmail(string? email) =>
            Erro(nameof(InvalidEmail), $"O e-mail '{email}' é inválido.");

        public override IdentityError DuplicateUserName(string userName) =>
            Erro(nameof(DuplicateUserName), $"O usuário '{userName}' já está cadastrado.");

        public override IdentityError DuplicateEmail(string email) =>
            Erro(nameof(DuplicateEmail), $"O e-mail '{email}' já está cadastrado.");

        public override IdentityError InvalidRoleName(string? role) =>
            Erro(nameof(InvalidRoleName), $"O papel '{role}' é inválido.");

        public override IdentityError DuplicateRoleName(string role) =>
            Erro(nameof(DuplicateRoleName), $"O papel '{role}' já existe.");

        public override IdentityError UserAlreadyHasPassword() =>
            Erro(nameof(UserAlreadyHasPassword), "Este usuário já tem uma senha.");

        public override IdentityError UserLockoutNotEnabled() =>
            Erro(nameof(UserLockoutNotEnabled), "O bloqueio não está habilitado para este usuário.");

        public override IdentityError UserAlreadyInRole(string role) =>
            Erro(nameof(UserAlreadyInRole), $"O usuário já tem o papel '{role}'.");

        public override IdentityError UserNotInRole(string role) =>
            Erro(nameof(UserNotInRole), $"O usuário não tem o papel '{role}'.");

        public override IdentityError PasswordTooShort(int length) =>
            Erro(nameof(PasswordTooShort), $"A senha deve ter pelo menos {length} caracteres.");

        public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
            Erro(nameof(PasswordRequiresUniqueChars), $"A senha deve ter pelo menos {uniqueChars} caracteres diferentes.");

        public override IdentityError PasswordRequiresNonAlphanumeric() =>
            Erro(nameof(PasswordRequiresNonAlphanumeric), "A senha deve ter pelo menos um símbolo (por exemplo: ! @ # $).");

        public override IdentityError PasswordRequiresDigit() =>
            Erro(nameof(PasswordRequiresDigit), "A senha deve ter pelo menos um número (0-9).");

        public override IdentityError PasswordRequiresLower() =>
            Erro(nameof(PasswordRequiresLower), "A senha deve ter pelo menos uma letra minúscula (a-z).");

        public override IdentityError PasswordRequiresUpper() =>
            Erro(nameof(PasswordRequiresUpper), "A senha deve ter pelo menos uma letra maiúscula (A-Z).");

        // O código (Code) continua o original em inglês: é o que o sistema usa para identificar o erro.
        private static IdentityError Erro(string codigo, string descricao) =>
            new() { Code = codigo, Description = descricao };
    }
}
