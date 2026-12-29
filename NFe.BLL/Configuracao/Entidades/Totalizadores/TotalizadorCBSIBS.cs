using NFe.Classes.Informacoes.Total;

namespace NFe.BLL.Configuracao.Entidades.Totalizadores
{
    public class TotalizadorCBSIBS
    {
        public TotalizadorCBSIBS(decimal cbsibsBaseCalculo,
            TotalizadorIBS totalizadorIBS,
            TotalizadorCBS totalizadorCBS,
            TotalizadorCBSIBSMonofasico totalizadorCBSIBSMonofasico,
            TotalizadorCBSIBSEstornoCredito totalizadorCBSIBSEstornoCredito,
            TotalizadorCBSIBSSimplesNacional totalizadorSimplesNacional = null)
        {
            CBSIBSBaseCalculo = cbsibsBaseCalculo;
            TotalizadorIBS = totalizadorIBS;
            TotalizadorCBS = totalizadorCBS;
            TotalizadorCBSIBSMonofasico = totalizadorCBSIBSMonofasico;
            TotalizadorCBSIBSEstornoCredito = totalizadorCBSIBSEstornoCredito;
            TotalizadorSimplesNacional = totalizadorSimplesNacional;
        }

        public TotalizadorCBSIBS(IBSCBSTot total)
        {
            CBSIBSBaseCalculo = total?.vBCIBSCBS ?? 0;

            if (total?.gIBS?.vIBS > 0 || total?.gIBS?.vCredPres > 0 || total?.gIBS?.vCredPresCondSus > 0)
            {
                TotalizadorIBS = new TotalizadorIBS(total?.gIBS);
            }

            if (total?.gCBS?.vCBS > 0 || total?.gCBS?.vCredPres > 0 || total?.gCBS?.vCredPresCondSus > 0)
            {
                TotalizadorCBS = new TotalizadorCBS(total?.gCBS);
            }

            if (total?.gMono?.vCBSMono > 0 || total?.gMono?.vCBSMonoRet > 0 || total?.gMono?.vCBSMonoReten > 0
                || total?.gMono?.vIBSMono > 0 || total?.gMono?.vIBSMonoRet > 0 || total?.gMono?.vIBSMonoReten > 0)
            {
                TotalizadorCBSIBSMonofasico = new TotalizadorCBSIBSMonofasico(total?.gMono);
            }

            if (total?.gEstornoCred?.vCBSEstCred > 0 || total?.gEstornoCred?.vIBSEstCred > 0)
            {
                TotalizadorCBSIBSEstornoCredito = new TotalizadorCBSIBSEstornoCredito(total?.gEstornoCred);
            }

            // Diferente dos quatro irmaos acima, a condicao NAO e "algum valor > 0": a W59h-20
            // (rejeicao 1276) confere PRESENCA do grupo contra presenca de item com grupo, e nao
            // valor - e zero e representavel (TDec1302RTC aceita "0.00"). Nota cujos itens levam
            // gTribSN com valor zero (6a faixa do Anexo I, IBS 0,00% em 2027-2028) tem total
            // PRESENTE e zerado, e testar "> 0" aqui perderia o grupo na releitura.
            if (total?.gTribSN != null)
            {
                TotalizadorSimplesNacional = new TotalizadorCBSIBSSimplesNacional(total.gTribSN);
            }
        }

        public decimal CBSIBSBaseCalculo { get; }

        public TotalizadorIBS TotalizadorIBS { get; }

        public TotalizadorCBS TotalizadorCBS { get; }

        public TotalizadorCBSIBSMonofasico TotalizadorCBSIBSMonofasico { get; }

        public TotalizadorCBSIBSEstornoCredito TotalizadorCBSIBSEstornoCredito { get; }

        /// <summary>
        /// gTribSN do total (W59h). <b>Parametro opcional e no FIM do construtor</b> porque a
        /// assinatura publica da NFe.BLL e contrato: ela entra por ProjectReference em
        /// repositorios vizinhos, e parametro novo no meio quebraria quem ja chama com os cinco
        /// posicionais.
        /// </summary>
        public TotalizadorCBSIBSSimplesNacional TotalizadorSimplesNacional { get; }

    }
}
