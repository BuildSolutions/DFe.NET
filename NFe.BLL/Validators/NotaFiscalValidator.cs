using FluentValidation;
using NFe.BLL.Configuracao.Entidades;
using System;
using System.Linq;
using DFe.Utils.Extensoes;
using NFe.BLL.Validators.Produtos;

namespace NFe.BLL.Validators
{
    public class NotaFiscalValidator : AbstractValidator<NotaFiscal>
    {
        public NotaFiscalValidator(DFe.Classes.Flags.ModeloDocumento modeloDocumento)
        {
            RuleFor(nfe => nfe.Numero).GreaterThan(0).WithMessage("Numero da NFe não informado!");
            RuleFor(nfe => nfe.NaturezaOperacaoDescricao).NotNull().WithMessage("Operação Fiscal não informada!");
            RuleFor(nfe => nfe.ETipoNFe).Must(tipo => tipo.EValido()).WithMessage("Tipo da NFe é inválido!");
            RuleFor(nfe => nfe.EFinalidadeNFe).Must(finalidade => finalidade.EValido()).WithMessage("Finalidade da NFe é inválido!");
            RuleFor(nfe => nfe.TipoNotaCreditoDebito).NotNull().When(nfe => nfe.EFinalidadeNFe == Classes.Informacoes.Identificacao.Tipos.FinalidadeNFe.fnNotaCredito || nfe.EFinalidadeNFe == Classes.Informacoes.Identificacao.Tipos.FinalidadeNFe.fnNotaDebito).WithMessage("Tipo da Nota de Crédito/Débito não informado!");
            // Credito ENTRA, debito SAI. Rejeicao 1161 confirmada em homologacao em 16/11/2026
            // (finNFe 5 transmitida como saida); a 1162 e o par dela, para o debito. A recusa
            // tambem esta na tela de NF-e, onde a mensagem aponta o cadastro da operacao
            // fiscal; aqui ela cobre quem emite por outro caminho.
            RuleFor(nfe => nfe.ETipoNFe).Equal(Classes.Informacoes.Identificacao.Tipos.TipoNFe.tnEntrada).When(nfe => nfe.EFinalidadeNFe == Classes.Informacoes.Identificacao.Tipos.FinalidadeNFe.fnNotaCredito).WithMessage("NF-e de Crédito tem de ser de ENTRADA (tpNF 0)!");
            RuleFor(nfe => nfe.ETipoNFe).Equal(Classes.Informacoes.Identificacao.Tipos.TipoNFe.tnSaida).When(nfe => nfe.EFinalidadeNFe == Classes.Informacoes.Identificacao.Tipos.FinalidadeNFe.fnNotaDebito).WithMessage("NF-e de Débito tem de ser de SAÍDA (tpNF 1)!");
            RuleFor(nfe => nfe.EPresencaComprador).Must(indPres => indPres.EValido()).WithMessage("Indicador de Presença do Comprador da NFe é inválido!");
            //RuleFor(nfe => nfe.EIndicadorIntermediador).Null().When(indPres => !NotaFiscal.IntermediadorObrigadorio.Contains(indPres.EPresencaComprador)).WithMessage("Indicador de Intermediador Obrigatório para os tipos de intermediário (2, 3, 4, 9)!");
            //RuleFor(nfe => nfe.EIndicadorIntermediador).NotNull().When(indPres => NotaFiscal.IntermediadorObrigadorio.Contains(indPres.EPresencaComprador)).WithMessage("Indicador de Intermediador Obrigatório para os tipos de intermediário (2, 3, 4, 9)!");
            RuleFor(nfe => nfe.DadosIntermediador).NotNull().When(nfe => nfe.EIndicadorIntermediador.EValido() && nfe.EIndicadorIntermediador == Classes.Informacoes.Identificacao.Tipos.IndicadorIntermediador.iiSitePlataformaTerceiros).WithMessage("Dados do intermediador não informados!");
            RuleFor(nfe => nfe.DataEmissao.Date).LessThanOrEqualTo(DateTime.Now.Date).WithMessage(_ => $"Data de Emissão é maior do que a Data Atual do Servidor: {DateTime.Now:dd/MM/yyyy}.");
            RuleFor(nfe => nfe.DataEmissao.Date).GreaterThanOrEqualTo(DateTime.Now.Date).When(nfe => nfe.DeveValidarDataEmissaoAtrasada).WithMessage(_ => $"Data de Emissão muito atrasada (Fora de Prazo).");
            //RuleFor(nfe => nfe.DataSaida.GetValueOrDefault().Date).LessThanOrEqualTo(DateTime.Now.Date).When(nfe => nfe.DataSaida != null || modeloDocumento == DFe.Classes.Flags.ModeloDocumento.NFe).WithMessage(_ => $"Data de Saída é maior do que a Data Atual do Servidor: {DateTime.Now:dd/MM/yyyy}");
            RuleFor(nfe => nfe.Emitente).NotNull().WithMessage("Emitente não informado!").DependentRules(() => RuleFor(nfe => nfe.Emitente).SetValidator(new EmitenteValidator()));
            RuleFor(nfe => nfe.Destinatario).NotNull().When(_ => modeloDocumento != DFe.Classes.Flags.ModeloDocumento.NFCe).WithMessage("Destinatário não informado!").DependentRules(() => RuleFor(nfe => nfe.Destinatario).SetValidator(new DestinatarioValidator(modeloDocumento == DFe.Classes.Flags.ModeloDocumento.NFCe)));
            RuleFor(nfe => nfe.DadosTransporte).SetValidator(new DadosTransporteValidator()).When(nfe => nfe.DadosTransporte != null).WithMessage("Dados de Transporte inválidos!");
            RuleFor(nfe => nfe.Total).NotNull().WithMessage("Totalizador da NFe não informado!");
            RuleForEach(nfe => nfe.Duplicatas).SetValidator(_ => new DuplicataValidator()).When(nfe => nfe.Duplicatas?.Count > 0).WithMessage((_, duplicata) => $"Dados inválidos do Parcela: {duplicata.Codigo}");
            RuleFor(nfe => nfe.Total.TotalizadorICMS.NFeValorTotal).Equal(parc => parc.Duplicatas.Sum(dup => dup.Valor)).When(nfe => nfe.Total?.TotalizadorICMS != null && nfe.DeveValidarValorTotalDaNfeEDuplicatas && nfe.Duplicatas?.Count > 0).WithMessage("Valor Total da NF-e não corresponde com o Somatório Total das duplicatas.");
            
            RuleFor(nfe => nfe.Produtos).NotNull().WithMessage("Produtos da NFe não informado!").DependentRules(() =>
            {
                // O imposto do regime antigo so e conferido onde ele VAI no XML: a mesma fonte que
                // o GetProdutoImposto usa (B25-80, Excecao 1). Sem isto, a nota de credito ou de
                // debito que nao leva esses grupos era recusada aqui pelo CST do cadastro com os
                // valores zerados - nove mensagens sobre um XML correto (NF-e 169, 22/12/2026).
                RuleForEach(nfe => nfe.Produtos).SetValidator(nfe => new ProdutoValidator(
                        deveValidarQuantidadeEValores: nfe.EFinalidadeNFe == Classes.Informacoes.Identificacao.Tipos.FinalidadeNFe.fnNormal || nfe.EFinalidadeNFe == Classes.Informacoes.Identificacao.Tipos.FinalidadeNFe.fnDevolucao,
                        deveValidarImpostoDoRegimeAntigo: DadosNFe.FinalidadeLevaImpostoDoRegimeAntigo(nfe.EFinalidadeNFe, nfe.TipoNotaCreditoDebito)))
                    .WithMessage((_, produto) => $"Dados inválidos do Produto: ({produto.Referencia}) {produto.Descricao}");
            });
            //RuleForEach(nfe => nfe.Produtos).SetValidator(new ProdutoValidator()).WithMessage((_, produto) => $"Dados inválidos do Produto: ({produto.Referencia}) {produto.Descricao}");
            RuleFor(nfe => nfe.FormasPagamento).NotNull().When(_ => modeloDocumento == DFe.Classes.Flags.ModeloDocumento.NFCe).WithMessage("Forma de Pagamento da NFCe não informado!").DependentRules(() =>
            {
                RuleForEach(nfe => nfe.FormasPagamento).SetValidator(new PagamentoValidator()).WithMessage((_, pagamento) => $"Dados inválidos do Pagamento: {pagamento.FormaPagamento}");
            });

            RuleFor(nfe => nfe.EnderecoEntrega).SetValidator(new EnderecoEntregaValidator(Enums.EPessoa.Destinatario)).When(nfe => nfe.EnderecoEntrega != null).WithMessage("Endereço de entrega inválido!");
            RuleFor(nfe => nfe.EnderecoRetirada).SetValidator(new EnderecoRetiradaValidator(Enums.EPessoa.Destinatario)).When(nfe => nfe.EnderecoRetirada != null).WithMessage("Endereço de retirada inválido!");

            RuleFor(nfe => nfe.Total.TotalizadorICMS.NFeValorTotal).GreaterThan(0).When(nfe => nfe.Total?.TotalizadorICMS != null && nfe.EFinalidadeNFe != Classes.Informacoes.Identificacao.Tipos.FinalidadeNFe.fnComplementar && nfe.EFinalidadeNFe != Classes.Informacoes.Identificacao.Tipos.FinalidadeNFe.fnAjuste).WithMessage("Valor Total da NF-e não pode ser 0 (zero).");
        }
    }
}
