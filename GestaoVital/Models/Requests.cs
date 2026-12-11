namespace GestaoVital.Models;

public record Login(string email, string senha);
public record CreateMedicine(string nome, string principioAtivo, string apresentacao, int estoqueMinimo);
public record Receive(long medicamentoId, string codigo, DateOnly validade, string localizacao, int quantidade, string motivo);
public record RecordMovement(long medicamentoId, long loteId, string tipo, int quantidade, string motivo);
public record Invite(string email, string papel, string unidade);
public record RoleChange(string papel);
public record StatusChange(string status);
public record ActivateInvite(string token, string nome, string senha);
