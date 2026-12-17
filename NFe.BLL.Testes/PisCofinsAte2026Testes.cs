using System;
using NFe.BLL;
using Xunit;

namespace NFe.BLL.Testes
{
    /// <summary>
    /// PIS e COFINS saem do XML a partir de 01/01/2027: os dois foram extintos em 31/12/2026 e
    /// substituídos pela CBS (LC 214/2025, EC 132/2023).
    /// <para>A regra foi apurada na fonte, não deduzida: no XSD do pacote atual os grupos
    /// <c>PIS</c>, <c>PISST</c>, <c>COFINS</c> e <c>COFINSST</c> são <c>minOccurs="0"</c>, e as
    /// regras que exigiam o grupo — <b>Q01-20</b> (rejeição 745) e <b>S01-20</b> (rejeição 748),
    /// ambas de modelo 55 — trazem a <i>"Exceção 2: A regra não se aplica para NF-e com data de
    /// emissão maior ou igual a 2027"</i> (NT 2025.002-RTC v1.61). Não há vedação de informar por
    /// ano: o que cai é a obrigação.</para>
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

        [Theory]
        [InlineData(2027)]
        [InlineData(2028)]
        [InlineData(2033)]
        public void De2027EmDiante_NaoLeva(int ano)
        {
            Assert.False(DadosNFe.DataLevaPisECofins(new DateTime(ano, 1, 1)));
        }

        /// <summary>
        /// A fronteira exata, que é onde um erro de comparação apareceria: o último instante de 2026
        /// ainda leva, o primeiro de 2027 não.
        /// </summary>
        [Fact]
        public void AFronteiraEhAViradaDoAno()
        {
            Assert.True(DadosNFe.DataLevaPisECofins(new DateTime(2026, 12, 31, 23, 59, 59)));
            Assert.False(DadosNFe.DataLevaPisECofins(new DateTime(2027, 1, 1, 0, 0, 0)));
        }

        /// <summary>
        /// O ICMS <b>fica</b> até 2032, e é o que separa esta regra da
        /// <see cref="DadosNFe.FinalidadeLevaImpostoDoRegimeAntigo"/>, que tira o regime antigo
        /// inteiro na nota de crédito e de débito (B25-80). As duas convivem: em 2027, uma nota
        /// normal sai sem PIS e COFINS mas com ICMS; uma nota de crédito sai só com IBS/CBS.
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
