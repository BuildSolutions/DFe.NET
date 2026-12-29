using NFe.BLL.Configuracao.Entidades.Produtos.Impostos;
using NFe.BLL.Configuracao.Entidades.Produtos.Impostos.ICMS;
using NFe.BLL.Validators.Produtos.Impostos;
using NFe.Classes.Informacoes.Detalhe.Tributacao.Estadual.Tipos;
using NFe.Classes.Informacoes.Detalhe.Tributacao.Federal.Tipos;
using Xunit;

namespace NFe.BLL.Testes
{
    /// <summary>
    /// A validação de ICMS, IPI, PIS e COFINS só vale onde esses grupos <b>vão no XML</b>.
    ///
    /// <para>Na nota de crédito e de débito que não os leva (B25-80, Exceção 1), o item chega ao
    /// validador com o <b>CST do cadastro</b> e os <b>valores zerados</b> — é o que o motor de cálculo
    /// de quem consome a biblioteca grava, porque o grupo não sai no documento. Validar ali recusava a
    /// emissão com nove mensagens ("Base de Cálculo do ICMS é inválida!", "Valor do PIS é inválido!"…)
    /// sobre um XML correto. Medido em 22/12/2026 na NF-e 169, <c>tpNFDebito</c> 04 (multa e juros).</para>
    ///
    /// <para>O par deste teste é o <c>GetProdutoImposto</c>: as duas decisões saem da mesma fonte
    /// (<see cref="DadosNFe.FinalidadeLevaImpostoDoRegimeAntigo"/>), senão o validador recusa o que o
    /// montador do XML omite.</para>
    /// </summary>
    public class ValidacaoDoImpostoDoRegimeAntigoTestes
    {
        /// <summary>
        /// O item como ele chega na nota de débito 04: CST de tributação normal e tudo zerado.
        /// </summary>
        private static Imposto ImpostoComCstTributadoEValoresZerados()
        {
            return new Imposto(
                icms: new ICMS00(origem: OrigemMercadoria.OmNacional,
                    modalidadeCalculo: DeterminacaoBaseIcms.DbiValorOperacao,
                    baseCalculo: 0m,
                    aliquota: 0m,
                    valorTotal: 0m),
                cbsibs: null,
                pis: new PIS(cst: CSTPIS.pis01, baseCalculo: 0m, valorTotal: 0m, aliquota: 0m),
                cofins: new COFINS(cst: CSTCOFINS.cofins01, baseCalculo: 0m, valorTotal: 0m, aliquota: 0m),
                ipi: null);
        }

        [Fact]
        public void ValidandoORegimeAntigo_ItemZeradoComCstTributado_ERecusado()
        {
            var resultado = new ImpostoValidator(deveValidarImpostoDoRegimeAntigo: true)
                .Validate(ImpostoComCstTributadoEValoresZerados());

            Assert.False(resultado.IsValid);
        }

        /// <summary>
        /// O caso da nota de crédito e de débito que não leva o regime antigo: o mesmo item passa,
        /// porque esses grupos não vão no XML e não há o que conferir.
        /// </summary>
        [Fact]
        public void SemORegimeAntigo_OMesmoItemPassa()
        {
            var resultado = new ImpostoValidator(deveValidarImpostoDoRegimeAntigo: false)
                .Validate(ImpostoComCstTributadoEValoresZerados());

            Assert.True(resultado.IsValid, string.Join(" | ", resultado.Errors));
        }

        /// <summary>
        /// Sem o regime antigo, nem a ausência do grupo é cobrada: o item da nota de crédito e de
        /// débito pode chegar sem ICMS, PIS e COFINS nenhum.
        /// </summary>
        [Fact]
        public void SemORegimeAntigo_ImpostoVazioPassa()
        {
            var vazio = new Imposto(icms: null, cbsibs: null, pis: null, cofins: null, ipi: null);

            var resultado = new ImpostoValidator(deveValidarImpostoDoRegimeAntigo: false).Validate(vazio);

            Assert.True(resultado.IsValid, string.Join(" | ", resultado.Errors));
        }
    }
}
