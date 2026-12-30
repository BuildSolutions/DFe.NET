using System;
using NFe.BLL;
using Xunit;

namespace NFe.BLL.Testes
{
    /// <summary>
    /// PIS e COFINS saem do XML a partir de <b>01/03/2027</b>, e não de 01/01/2027: a decisão de
    /// 21/12/2026 nas ADI 8.053 e 8.071 suspendeu, de 01/01 a 28/02/2027, a eficácia das revogações
    /// do art. 22 da EC 132/2023 e do art. 542 da LC 214/2025, <i>"assegurada a continuidade jurídica
    /// ininterrupta do regime vigente em 31 de dezembro de 2026, quais sejam, PIS/PASEP, COFINS, IPI,
    /// IOF-Seguros, ICMS e ISS, até 1º de março de 2027"</i>, e fixou 01/03/2027 como marco único e
    /// improrrogável para o início da cobrança da CBS.
    /// <para>O leiaute permite informar nos dois meses: no XSD do pacote atual os grupos <c>PIS</c>,
    /// <c>PISST</c>, <c>COFINS</c> e <c>COFINSST</c> são <c>minOccurs="0"</c>, e as regras que
    /// exigiam o grupo — <b>Q01-20</b> (rejeição 745) e <b>S01-20</b> (rejeição 748), ambas de
    /// modelo 55 — trazem a <i>"Exceção 2: A regra não se aplica para NF-e com data de emissão maior
    /// ou igual a 2027"</i> (NT 2025.002-RTC v1.61). A exceção remove a <b>exigência</b>, não cria
    /// vedação: por isso omitir em janeiro e fevereiro de 2027 seria omitir tributo devido, sem
    /// nenhuma rejeição avisando.</para>
    /// <para>O que este teste trava é o <b>critério</b>: a data é a do documento, nunca a de hoje.
    /// Nota de 2026 transmitida ou regravada em 2027 continua levando PIS e COFINS, porque o fato
    /// gerador foi em 2026 — trocar por <c>DateTime.Now</c> faz a virada do ano reescrever documento
    /// do ano anterior.</para>
    /// </summary>
    public class PisCofinsAte2026Testes
    {
        [Theory]
        [InlineData(2024)]
        [InlineData(2025)]
        [InlineData(2026)]
        public void Ate2026_LevaPisECofins(int ano)
        {
            Assert.True(DadosNFe.DataLevaPisECofins(new DateTime(ano, 6, 15)));
        }

        /// <summary>
        /// Janeiro e fevereiro de 2027 <b>ainda levam</b>: é o período que a ADI 8.053 manteve sob o
        /// regime vigente em 31/12/2026.
        /// </summary>
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public void JaneiroEFevereiroDe2027_AindaLevam(int mes)
        {
            Assert.True(DadosNFe.DataLevaPisECofins(new DateTime(2027, mes, 15)));
        }

        [Theory]
        [InlineData(2027)]
        [InlineData(2028)]
        [InlineData(2033)]
        public void DeMarcoDe2027EmDiante_NaoLeva(int ano)
        {
            Assert.False(DadosNFe.DataLevaPisECofins(new DateTime(ano, 3, 1)));
        }

        /// <summary>
        /// A fronteira exata, que é onde um erro de comparação apareceria: o último instante de
        /// 28/02/2027 ainda leva, o primeiro de 01/03/2027 não.
        /// </summary>
        [Fact]
        public void AFronteiraEhPrimeiroDeMarcoDe2027()
        {
            Assert.True(DadosNFe.DataLevaPisECofins(new DateTime(2027, 2, 28, 23, 59, 59)));
            Assert.False(DadosNFe.DataLevaPisECofins(new DateTime(2027, 3, 1, 0, 0, 0)));
        }

        /// <summary>
        /// O ICMS <b>fica</b> até 2032, e é o que separa esta regra da
        /// <see cref="DadosNFe.FinalidadeLevaImpostoDoRegimeAntigo"/>, que tira o regime antigo
        /// inteiro na nota de crédito e de débito (B25-80). As duas convivem: em março de 2027, uma
        /// nota normal sai sem PIS e COFINS mas com ICMS; uma nota de crédito sai só com IBS/CBS.
        /// </summary>
        [Fact]
        public void AsDuasRegrasSaoIndependentes()
        {
            Assert.False(DadosNFe.DataLevaPisECofins(new DateTime(2027, 5, 1)));

            Assert.True(DadosNFe.FinalidadeLevaImpostoDoRegimeAntigo(
                NFe.Classes.Informacoes.Identificacao.Tipos.FinalidadeNFe.fnNormal, 0));

            Assert.False(DadosNFe.FinalidadeLevaImpostoDoRegimeAntigo(
                NFe.Classes.Informacoes.Identificacao.Tipos.FinalidadeNFe.fnNotaCredito, 1));
        }
    }
}
