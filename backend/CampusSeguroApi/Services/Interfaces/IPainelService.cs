// Importa Task, usado nos métodos assíncronos.
using System.Threading.Tasks;

// Define o "contrato" do painel da equipe.
public interface IPainelService
{
    // Monta os números e as listas do painel.
    Task<PainelDto> MontarAsync();
}
