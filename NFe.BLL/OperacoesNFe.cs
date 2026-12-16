using System;
using System.Collections.Generic;
using System.Linq;
using DFe.Utils;
using NFe.BLL.Configuracao.Entidades;
using NFe.Classes.Servicos.Consulta;
using NFe.Classes.Servicos.Evento;
using NFe.Classes.Servicos.ConsultaCadastro;
using NFe.Classes.Servicos.DistribuicaoDFe;
using NFe.Classes.Servicos.Inutilizacao;
using NFe.Classes.Servicos.Recepcao;
using NFe.Classes.Servicos.Recepcao.Retorno;
using NFe.Classes.Servicos.Suframa;
using NFe.Classes.Servicos.Tipos;
using NFe.Servicos;
using NFe.Servicos.Retorno;
using NFe.Utils;

namespace NFe.BLL
{
    public class OperacoesNFe : IDisposable
    {
        private readonly ConfiguracaoServico _cfgServico;
        private ServicosNFe _servicosNFe;
        private ServicosNFe _servicosNFeInstancia
        {
            get
            {
                _servicosNFe = _servicosNFe ?? new ServicosNFe(_cfgServico);
                return _servicosNFe;
            }
            set
            {
                _servicosNFe = value;
            }
        }

        /// <summary>
        ///     A MESMA configuracao que veio pelo construtor, exposta para leitura: o consumidor precisa
        ///     dela para salvar o XML em disco (<see cref="NFe.Utils.PathHelper"/>) sem receber a
        ///     configuracao por um segundo caminho, que poderia divergir desta.
        ///     <para>E um getter de expressao, nao um campo: devolve a referencia do <c>_cfgServico</c>,
        ///     sem criar instancia nenhuma.</para>
        /// </summary>
        public ConfiguracaoServico CfgServico => _cfgServico;

        public OperacoesNFe(ConfiguracaoServico cfgServico)
        {
            _cfgServico = cfgServico;
            //_servicosNFe = new ServicosNFe(cfgServico);
        }

        public RetornoConsultaGtin ConsultarGtinProduto(string codigoBarrasGtin, out string erro)
        {
            erro = string.Empty;
            //var servicoNFe = new ServicosNFe(ConfiguracaoServico.Instancia);
            var consultaGtin = _servicosNFeInstancia.ConsultaGtin(codigoBarrasGtin.PadLeft(14, '0'));
            if (consultaGtin.retConsGtin.cStat == 9490)
            {
                return consultaGtin;
            }

            erro = string.Format("Não foi possível consultar o código de barras.{0}{0}Status:{1}{0}Motivo:{2}",
                    Environment.NewLine,
                    consultaGtin.retConsGtin.cStat,
                    consultaGtin.retConsGtin.xMotivo);

            return null;
        }

        public bool ConsultarStatusSefaz(out string erro)
        {
            erro = string.Empty;
            //var servicoNFe = new ServicosNFe(ConfiguracaoServico.Instancia);
            var statusServico = _servicosNFeInstancia.NfeStatusServico();
            if (statusServico.Retorno.cStat == 107)
            {
                return true;
            }

            erro = string.Format("Não foi possível verificar o status do SEFAZ-SP.{0}{0}Status:{1}{0}Motivo:{2}",
                            Environment.NewLine,
                            statusServico.Retorno.cStat,
                            statusServico.Retorno.xMotivo);
            return false;
        }

        public RetornoNfeDistDFeInt DownloadXmlNFe(string uf, string cnpj, string chaveAcesso, out string erro)
        {
            erro = string.Empty;
            var retornoConsulta = _servicosNFeInstancia.NfeDistDFeInteresse(uf, cnpj, chNFE: chaveAcesso);

            if (retornoConsulta.Retorno.cStat == 138)
            {
                return retornoConsulta;
            }
            else if (retornoConsulta.Retorno.cStat == 137)
            {
                erro = "Arquivo xml não liberado para download.\r\n\rPrazo de até 24hrs para ser liberado o download do arquivo xml.";
                return null;
            }

            erro = string.Format("({0}) {1}",
                    retornoConsulta.Retorno.cStat,
                    retornoConsulta.Retorno.xMotivo);
            return null;
        }

        /// <summary>
        ///     Consulta a situação cadastral, com base na UF/Documento
        ///     <para>O documento pode ser: CPF ou CNPJ. O serviço avaliará o tamanho da string passada e determinará se a coonsulta será por CPF ou por CNPJ</para>
        /// </summary>
        /// <param name="uf">Sigla da UF consultada, informar 'SU' para SUFRAMA.</param>
        /// <param name="tipoDocumento">Tipo do documento</param>
        /// <param name="documento">CPF ou CNPJ</param>
        /// <returns>Retorna um objeto da classe RetornoNfeConsultaCadastro com o retorno do serviço NfeConsultaCadastro</returns>
        public bool ConsultaCadastroDestinatario(string uf, ConsultaCadastroTipoDocumento tipoDocumento,
            string documento, out string erro)
        {
            erro = string.Empty;
            //var servicoNFe = new ServicosNFe(ConfiguracaoServico.Instancia);
            var retornoConsulta = _servicosNFeInstancia.NfeConsultaCadastro(uf, tipoDocumento, documento);

            if (retornoConsulta.Retorno.infCons.cStat != 0)
            {
                string dataBaixaContribuinte = retornoConsulta.Retorno.infCons?.infCad?.dBaixa;
                if (!string.IsNullOrEmpty(dataBaixaContribuinte))
                {
                    dataBaixaContribuinte = "Empresa baixada em: " + dataBaixaContribuinte;
                }

                string contribuinteNaoHabilitado = string.Empty;
                if (retornoConsulta.Retorno.infCons.infCad?.cSit == 0)
                {
                    contribuinteNaoHabilitado = "Contribuinte não habilitado";

                    erro = string.Format("{2}O Cliente Selecionado possui alertas na receita federal que restringem a emissão da NFe.{2}{2}({0}) {1} {2}{3}{2}{4}",
                        retornoConsulta.Retorno.infCons.cStat,
                        retornoConsulta.Retorno.infCons.xMotivo,
                        Environment.NewLine,
                        dataBaixaContribuinte,
                        contribuinteNaoHabilitado);
                    return false;
                }

                return true;
            }

            erro = "Falha ao consultar o status do destinatário no SEFAZ.";
            return false;
        }

        /// <summary>
        ///     Envia um evento do tipo "Cancelamento"
        /// </summary>
        /// <returns>Retorna um objeto da classe <see cref="RetornoRecepcaoEvento"/> com o retorno do serviço <see cref="RecepcaoEventoGenerico"/></returns>
        public RetornoRecepcaoEvento RecepcaoEventoCancelamento(int idlote, int sequenciaEvento, string protocoloCancelamento,
            string chaveNFe, string correcao, string cpfcnpj, out string erro)
        {
            return RecepcaoEventoGenerico(new EventoRequisicao
            {
                IdLote = idlote,
                SequenciaEvento = sequenciaEvento,
                ChaveAcesso = chaveNFe,
                CpfCnpjAutor = cpfcnpj,
                CodigoEvento = NFeTipoEvento.TeNfeCancelamento,
                Justificativa = correcao,
                ProtocoloEvento = protocoloCancelamento
            }, out erro);
        }

        /// <summary>
        ///     Envia um evento do tipo "Carta de Correção"
        /// </summary>
        /// <returns>Retorna um objeto da classe <see cref="RetornoRecepcaoEvento"/> com o retorno do serviço <see cref="RecepcaoEventoGenerico"/></returns>
        public RetornoRecepcaoEvento RecepcaoEventoCartaCorrecao(int idlote, int sequenciaEvento,
            string chaveNFe, string correcao, string cpfcnpj, out string erro)
        {
            return RecepcaoEventoGenerico(new EventoRequisicao
            {
                IdLote = idlote,
                SequenciaEvento = sequenciaEvento,
                ChaveAcesso = chaveNFe,
                CpfCnpjAutor = cpfcnpj,
                CodigoEvento = NFeTipoEvento.TeNfeCartaCorrecao,
                Texto = correcao
            }, out erro);
        }

        /// <summary>
        ///     Envia um evento de manifestação do destinatário (210200, 210210, 210220 e 210240).
        /// </summary>
        /// <remarks>
        ///     O <paramref name="correcao"/> e a justificativa, que so o 210240 (Operacao nao Realizada)
        ///     exige. A versao anterior deste metodo passava <c>null</c> fixo para o
        ///     <c>NFe.Servicos</c> e descartava o argumento em silencio.
        /// </remarks>
        public RetornoRecepcaoEvento RecepcaoEventoManifestoDestinatario(int idlote, NFeTipoEvento nfeTipoEventoManifestacaoDestinatario, int sequenciaEvento,
            string chaveNFe, string correcao, string cpfcnpj, out string erro)
        {
            return RecepcaoEventoGenerico(new EventoRequisicao
            {
                IdLote = idlote,
                SequenciaEvento = sequenciaEvento,
                ChaveAcesso = chaveNFe,
                CpfCnpjAutor = cpfcnpj,
                CodigoEvento = nfeTipoEventoManifestacaoDestinatario,
                Justificativa = correcao
            }, out erro);
        }

        /// <summary>
        ///     Transmite qualquer evento do leiaute, escolhendo o metodo do <see cref="ServicosNFe"/> pelo
        ///     <b>tpEvento</b> da requisicao.
        ///     <para>E o UNICO ponto desta camada que escolhe metodo de evento. Ate 15/12/2026 existia um
        ///     <c>RecepcaoEvento</c> privado que conhecia seis eventos e respondia "Servico nao
        ///     configurado" para o resto: era ele a lista branca que prendia o sistema ao cancelamento, a
        ///     carta de correcao e a manifestacao. Ele foi removido, e os tres metodos publicos de sempre
        ///     (<see cref="RecepcaoEventoCancelamento"/>, <see cref="RecepcaoEventoCartaCorrecao"/> e
        ///     <see cref="RecepcaoEventoManifestoDestinatario"/>) delegam para ca.</para>
        ///     <para>Ate 16/12/2026 a escolha era pelo NOME do metodo, que o chamador guardava numa coluna
        ///     de catalogo. O nome nao acrescentava nada: o tpEvento ja determina o metodo (a manifestacao
        ///     do destinatario e o unico muitos-para-um, com quatro codigos no mesmo servico), e gravar
        ///     nome de metodo C# na base do cliente fazia um <c>rename</c> aqui virar base errada, em
        ///     silencio. Evento novo custa um <c>case</c> aqui, e nada mais.</para>
        ///     <para>O codigo trafega como <see cref="NFeTipoEvento"/>, e nao como texto: os valores do enum
        ///     SAO os numeros do leiaute (<c>TeNfeCartaCorrecao = 110110</c>), entao nao ha tabela de-para -
        ///     so havia ida e volta por <c>string</c>, que o compilador nao conferia.</para>
        /// </summary>
        /// <param name="requisicao">O que o evento precisa; cada evento usa so o que lhe diz respeito.</param>
        /// <returns>O retorno do servico, ou <c>null</c> com <paramref name="erro"/> preenchido.</returns>
        public RetornoRecepcaoEvento RecepcaoEventoGenerico(EventoRequisicao requisicao, out string erro)
        {
            erro = string.Empty;

            if (requisicao == null)
            {
                erro = "Requisicao do evento nao informada.";
                return null;
            }

            var idLote = requisicao.IdLote;
            var sequencia = requisicao.SequenciaEvento;
            var chave = requisicao.ChaveAcesso;
            var cpfCnpj = requisicao.CpfCnpjAutor;

            RetornoRecepcaoEvento retorno;

            try
            {
                switch (requisicao.CodigoEvento)
                {
                    case NFeTipoEvento.TeNfeCartaCorrecao:
                        retorno = _servicosNFeInstancia.RecepcaoEventoCartaCorrecao(idLote, sequencia, chave,
                            requisicao.Texto, cpfCnpj);
                        break;

                    case NFeTipoEvento.TeNfeCancelamento:
                        retorno = _servicosNFeInstancia.RecepcaoEventoCancelamento(idLote, sequencia,
                            requisicao.ProtocoloEvento, chave, requisicao.Justificativa, cpfCnpj);
                        break;

                    case NFeTipoEvento.TeNfeCancelamentoSubstituicao:
                        retorno = _servicosNFeInstancia.RecepcaoEventoCancelamentoPorSubstituicao(idLote, sequencia,
                            requisicao.ProtocoloEvento, chave, requisicao.Justificativa, cpfCnpj,
                            _cfgServico.cUF, "1.0", requisicao.Texto);
                        break;

                    case NFeTipoEvento.TeMdConfirmacaoDaOperacao:
                    case NFeTipoEvento.TeMdCienciaDaOperacao:
                    case NFeTipoEvento.TeMdDesconhecimentoDaOperacao:
                    case NFeTipoEvento.TeMdOperacaoNaoRealizada:
                        retorno = _servicosNFeInstancia.RecepcaoEventoManifestacaoDestinatario(idLote, sequencia,
                            chave, requisicao.CodigoEvento, cpfCnpj, requisicao.Justificativa);
                        break;

                    case NFeTipoEvento.TeNfeCancelamentoEvento:
                        retorno = _servicosNFeInstancia.RecepcaoEventoCancelamentoEvento(idLote, sequencia,
                            cpfCnpj, chave, requisicao.CodigoEventoCancelado,
                            requisicao.ProtocoloEvento);
                        break;

                    case NFeTipoEvento.TeNfeCancInsucessoNaEntregadaNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoCancInsucessoEntrega(idLote, sequencia,
                            cpfCnpj, chave, requisicao.ProtocoloEvento);
                        break;

                    case NFeTipoEvento.TeNfeCancComprovanteDeEntregadaNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoCancComprovanteEntrega(idLote, sequencia,
                            cpfCnpj, chave, requisicao.ProtocoloEvento);
                        break;

                    case NFeTipoEvento.TeNfeCancConciliacaoFinanceiraNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoCancConciliacaoFinanceira(idLote, sequencia,
                            cpfCnpj, chave, requisicao.ProtocoloEvento);
                        break;

                    case NFeTipoEvento.TeNfePagamentoIntegralNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoPagamentoIntegral(idLote, sequencia,
                            cpfCnpj, chave);
                        break;

                    case NFeTipoEvento.TeNfeAtualizacaoDataPrevisaoEntregaNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoAtualizacaoPrevisaoEntrega(idLote, sequencia,
                            cpfCnpj, chave, requisicao.DataInformada ?? DateTime.Today);
                        break;

                    case NFeTipoEvento.TeNfePerecimentoTransporteNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoPerecimentoTransporte(idLote, sequencia,
                            cpfCnpj, chave, ObterPerecimentos(requisicao));
                        break;

                    case NFeTipoEvento.TeNfePerecimentoTransporteAdquirenteNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoPerecimentoTransporteAdquirente(idLote, sequencia,
                            cpfCnpj, chave, ObterPerecimentos(requisicao));
                        break;

                    case NFeTipoEvento.TeNfeImportacaoAlcZfmNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoImportacaoAlcZfm(idLote, sequencia,
                            cpfCnpj, chave, requisicao.Itens.Select(item => new gConsumo
                            {
                                nItem = item.Numero,
                                vIBS = item.ValorIBS,
                                vCBS = item.ValorCBS,
                                gControleEstoque = new gControleEstoqueConsumo
                                {
                                    qtde = item.Quantidade,
                                    unidade = item.Unidade
                                }
                            }).ToList());
                        break;

                    case NFeTipoEvento.TeNfeFornecimentoNaoRealizadoNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoFornecimentoNaoRealizado(idLote, sequencia,
                            cpfCnpj, chave, requisicao.Itens.Select(item => new gItemNaoFornecido
                            {
                                nItem = item.Numero,
                                vIBS = item.ValorIBS,
                                vCBS = item.ValorCBS,
                                gControleEstoque = new gControleEstoqueItemNaoFornecido
                                {
                                    qNaoFornecida = item.Quantidade,
                                    uNaoFornecida = item.Unidade
                                }
                            }).ToList());
                        break;

                    case NFeTipoEvento.TeNfeImobilizacaoItemNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoImobilizacaoItem(idLote, sequencia,
                            cpfCnpj, chave, requisicao.Itens.Select(item => new gImobilizacao
                            {
                                nItem = item.Numero,
                                vIBS = item.ValorIBS,
                                vCBS = item.ValorCBS,
                                gControleEstoque = new gControleEstoqueImobilizacao
                                {
                                    qImobilizado = item.Quantidade,
                                    uImobilizado = item.Unidade
                                }
                            }).ToList());
                        break;

                    case NFeTipoEvento.TeNfeApropriacaoCreditoCombustivelNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoApropriacaoCreditoCombustivel(idLote, sequencia,
                            cpfCnpj, chave, requisicao.Itens.Select(item => new gConsumoComb
                            {
                                nItem = item.Numero,
                                vIBS = item.ValorIBS,
                                vCBS = item.ValorCBS,
                                gControleEstoque = new gControleEstoqueConsumoComb
                                {
                                    qComb = item.Quantidade,
                                    uComb = item.Unidade
                                }
                            }).ToList());
                        break;

                    case NFeTipoEvento.TeNfeApropriacaoCreditoBensServicosNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoApropriacaoCreditoBensServicos(idLote, sequencia,
                            cpfCnpj, chave, requisicao.Itens.Select(item => new gCredito
                            {
                                nItem = item.Numero,
                                vCredIBS = item.ValorIBS,
                                vCredCBS = item.ValorCBS
                            }).ToList());
                        break;

                    case NFeTipoEvento.TeNfeApropriacaoCredPresumidoNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoApropriacaoCredPresumido(idLote, sequencia,
                            cpfCnpj, chave, requisicao.Itens.Select(item => new gCredPresOper
                            {
                                nItem = item.Numero,
                                vBCCredPres = item.BaseCalculo,
                                cCredPres = item.Codigo,
                                gIBSCredPres = new gCredPresTributo
                                {
                                    pCredPres = item.PercentualIBS,
                                    vCredPres = item.ValorIBS
                                },
                                gCBSCredPres = new gCredPresTributo
                                {
                                    pCredPres = item.PercentualCBS,
                                    vCredPres = item.ValorCBS
                                }
                            }).ToList());
                        break;

                    case NFeTipoEvento.TeNfeAceiteDebitoNotaCreditoNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoAceiteDebitoNotaCredito(idLote, sequencia,
                            cpfCnpj, chave, ObterAceitacao(requisicao));
                        break;

                    case NFeTipoEvento.TeNfeManifestacaoTransfCredIBSNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoManifestacaoTransfCredIBS(idLote, sequencia,
                            cpfCnpj, chave, ObterAceitacao(requisicao));
                        break;

                    case NFeTipoEvento.TeNfeManifestacaoTransfCredCBSNFe:
                        retorno = _servicosNFeInstancia.RecepcaoEventoManifestacaoTransfCredCBS(idLote, sequencia,
                            cpfCnpj, chave, ObterAceitacao(requisicao));
                        break;

                    default:
                        erro = string.Format("Evento nao configurado nesta versao ({0}).",
                            (int)requisicao.CodigoEvento);
                        return null;
                }
            }
            catch (ArgumentException excecao)
            {
                // O proprio ServicosNFe recusa dado que o leiaute nao aceita (item faltando, protocolo em
                // branco, 110001 sobre 110001), e a mensagem dele e mais precisa do que qualquer uma que
                // este metodo saberia escrever.
                erro = excecao.Message;
                return null;
            }

            if (!ValidarRetornoEvento(retorno, out erro))
            {
                return null;
            }

            return retorno;
        }

        /// <summary>
        /// Itens do perecimento (112130 e 211124).
        /// <para><b>Atencao ao par de vIBS/vCBS repetido.</b> O <c>e112130_v1.00.xsd</c> pede os dois
        /// valores em DOIS lugares, com significados diferentes e os dois obrigatorios: em
        /// <c>gPerecimento</c> e o "valor do IBS/CBS <b>na Nota de Fornecimento</b> correspondente a
        /// quantidade perecida", e em <c>gControleEstoque</c> e o "valor do <b>credito a ser
        /// estornado</b> referente as aquisicoes". A tela so coleta UM par por item, entao o segundo vai
        /// com o mesmo numero - o que so esta certo quando o credito a estornar e igual ao valor da nota.
        /// Nao da para remover: o XSD os exige.</para>
        /// <para>Nao morde hoje: os dois eventos so vigoram em <b>05/04/2027</b> e o catalogo os recusa
        /// por vigencia. Resolver de verdade pede uma segunda coluna na grade de itens e em
        /// <c>dfe_evento_item</c>; esta no <c>tasks/BACKLOG.md</c>, pela regra da secao 3.10 (regra fiscal
        /// so entra com evidencia, e aqui falta saber o que o cliente informa).</para>
        /// <para>Os outros eventos de item <b>nao</b> tem esse par duplo - conferido XSD a XSD em
        /// 16/12/2026: em <c>112120</c>, <c>112140</c>, <c>211124</c>, <c>211130</c> e <c>211140</c> o
        /// <c>gControleEstoque</c> tem so quantidade e unidade.</para>
        /// </summary>
        private static List<gPerecimento> ObterPerecimentos(EventoRequisicao requisicao)
        {
            return requisicao.Itens.Select(item => new gPerecimento
            {
                nItem = item.Numero,
                vIBS = item.ValorIBS,
                vCBS = item.ValorCBS,
                gControleEstoque = new gControleEstoque
                {
                    qPerecimento = item.Quantidade,
                    uPerecimento = item.Unidade,
                    vIBS = item.ValorIBS,
                    vCBS = item.ValorCBS
                }
            }).ToList();
        }

        private static IndicadorAceitacao ObterAceitacao(EventoRequisicao requisicao)
        {
            return requisicao.Aceita ? IndicadorAceitacao.Aceite : IndicadorAceitacao.NaoAceite;
        }

        private bool ValidarRetornoEvento(RetornoRecepcaoEvento retornoEvento, out string erro)
        {
            erro = string.Empty;
            if (retornoEvento.Retorno.cStat != 128 // Lote processado
                && retornoEvento.Retorno.cStat != 135 // Recebido pelo Sistema de Registro de Eventos, com vinculação do evento na NFe
                && retornoEvento.Retorno.cStat != 138 // Recebido pelo Sistema de Registro de Eventos – vinculação do evento à respectiva NF-e prejudicada 
                && retornoEvento.Retorno.cStat != 155) // Cancelamento homologado fora de prazo
            {
                erro = string.Format("Falha ao registrar o evento da {2}.\r\n({0}) {1}",
                    retornoEvento.Retorno.cStat,
                    retornoEvento.Retorno.xMotivo,
                    _cfgServico.ModeloDocumento);
                return false;
            }

            if (retornoEvento.ProcEventosNFe == null
                || retornoEvento.ProcEventosNFe.Count == 0)
            {
                erro = string.Format("Lote do evento aceito ({0}) mas sem evento processado no retorno.",
                    retornoEvento.Retorno.cStat);
                return false;
            }

            var tpEvento = retornoEvento.ProcEventosNFe[0]?.evento.infEvento.tpEvento;
            int strCStat = retornoEvento.ProcEventosNFe[0]?.retEvento?.infEvento?.cStat ?? 0;
            string strchNFe = retornoEvento.ProcEventosNFe[0]?.evento?.infEvento?.chNFe;
            int nroNFe = 0;
            if (strchNFe?.Length == 44)
            {
                int.TryParse(strchNFe.Substring(25, 9), out nroNFe);
            }
            string xMotivo = retornoEvento.ProcEventosNFe[0]?.retEvento?.infEvento?.xMotivo;

            if (strCStat != 135
                && strCStat != 136 // Registrado, com o evento vinculado a NF-e ainda nao autorizada
                && strCStat != 138 // Recebido pelo Sistema de Registro de Eventos – vinculação do evento à respectiva NF-e prejudicada 
                && strCStat != 155) // Cancelamento homologado fora de prazo
            {
                if (strCStat == 573
                    && (tpEvento == NFeTipoEvento.TeMdCienciaDaOperacao
                        || tpEvento == NFeTipoEvento.TeMdDesconhecimentoDaOperacao
                        || tpEvento == NFeTipoEvento.TeMdConfirmacaoDaOperacao
                        || tpEvento == NFeTipoEvento.TeMdOperacaoNaoRealizada))
                {
                    return true;
                }

                if (tpEvento == NFeTipoEvento.TeNfeCancelamento // Cancelamento
                    && strCStat == 690)
                {
                    xMotivo += "\r\n\r\nCancele a CT-e ou a MDF-e vinculada à esta NF-e e repita a operação.\r\nSe a CT-e ou a MDF-e já foi cancelada recentemente aguardar 15 minutos e tentar novamente.";
                }

                erro = string.Format("Não foi possível registrar o evento ({4}) para a {5} {0}{1}{1}Status: {1}{2}{1}{1}Motivo: {1}{3}",
                    nroNFe,
                    Environment.NewLine,
                    strCStat,
                    xMotivo,
                    tpEvento.Descricao(),
                    _cfgServico.ModeloDocumento);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     Envia uma ou mais NFe
        /// </summary>
        /// <param name="idLote">ID do Lote</param>
        /// <param name="indSinc">Indicador de Sincronização</param>
        /// <param name="nFes">Lista de NFes a serem enviadas</param>
        /// <returns>Retorna um objeto da classe RetornoNFeAutorizacao com com os dados do resultado da transmissão</returns>
        public RetornoNFeAutorizacao NFeAutorizacao(int idLote, IndicadorSincronizacao indSinc, List<Classes.NFe> nfes, out string erro)
        {
            erro = string.Empty;
            //var servicoNFe = new ServicosNFe(ConfiguracaoServico.Instancia);

            var retornoConsulta = _servicosNFeInstancia.NFeAutorizacao(idLote, indSinc, nfes);

            ValidarAutorizacao(retornoConsulta.Retorno, out erro);

            return retornoConsulta;
        }

        private bool ValidarAutorizacao(retEnviNFe retornoAutorizacao, out string erro)
        {
            erro = string.Empty;

            if (retornoAutorizacao.cStat == 104)
            {
                // Autorizada e o que NfeSituacao diz que e: 100, 120 (autorizada com
                // avisos, NT 2026.002) e 150 (fora de prazo). Tratar o 120 como erro
                // faz o sistema abandonar nota que a SEFAZ autorizou, e a reemissao
                // volta como 204 (duplicidade).
                if (retornoAutorizacao.protNFe?.infProt == null)
                {
                    erro = string.Format("({0}) {1} - lote processado sem protocolo no retorno.",
                        retornoAutorizacao.cStat,
                        retornoAutorizacao.xMotivo);
                    return false;
                }

                if (!NfeSituacao.Autorizada(retornoAutorizacao.protNFe.infProt.cStat))
                {
                    erro = string.Format("({0}) {1}",
                        retornoAutorizacao.protNFe.infProt.cStat,
                        retornoAutorizacao.protNFe.infProt.xMotivo);

                    if (retornoAutorizacao.protNFe.infProt.cStat == 204)
                    {
                        erro += "\r\n\r\nClique no botão Serializar Protocolo.";
                    }

                    return false;
                }

                return true;
            }
            else if (retornoAutorizacao.cStat != 103)
            {
                erro = string.Format("({0}) {1}",
                    retornoAutorizacao.cStat,
                    retornoAutorizacao.xMotivo);
            }

            return true;
        }

        /// <summary>
        ///     Recebe o retorno do processamento de uma ou mais NFe's pela SEFAZ
        /// </summary>
        /// <param name="recibo"></param>
        /// <returns>Retorna um objeto da classe RetornoNFeRetAutorizacao com com os dados do processamento do lote</returns>
        public RetornoNFeRetAutorizacao NFeRetAutorizacao(string recibo, out string erro)
        {
            erro = string.Empty;
            //var servicoNFe = new ServicosNFe(ConfiguracaoServico.Instancia);

            var consultarRecibo = _servicosNFeInstancia.NFeRetAutorizacao(recibo);

            if (!ValidarRetornoAutorizacao(consultarRecibo.Retorno, out erro))
            {
                return null;
            }

            return consultarRecibo;
        }

        private bool ValidarRetornoAutorizacao(retConsReciNFe retornoAutorizacao, out string erro)
        {
            erro = string.Empty;
            if (retornoAutorizacao.cStat != 104)
            {
                if (retornoAutorizacao.cStat == 105) // Lote em processamento
                {
                    erro = string.Format("({0}) {1}\r\n\r\nServidor do SEFAZ está sobrecarregado.\r\nAguarde alguns minutos e tente novamente mais tarde.",
                        retornoAutorizacao.cStat,
                        retornoAutorizacao.xMotivo);
                    return false;
                }

                erro = string.Format("({0}) {1}",
                    retornoAutorizacao.cStat,
                    retornoAutorizacao.xMotivo);
                return false;
            }

            if (retornoAutorizacao.protNFe == null
                || retornoAutorizacao.protNFe.Count == 0
                || retornoAutorizacao.protNFe[0]?.infProt == null)
            {
                erro = string.Format("({0}) {1} - lote processado sem protocolo no retorno.",
                    retornoAutorizacao.cStat,
                    retornoAutorizacao.xMotivo);
                return false;
            }

            if (!NfeSituacao.Autorizada(retornoAutorizacao.protNFe[0].infProt.cStat))
            {
                erro = string.Format("({0}) {1}",
                        retornoAutorizacao.protNFe[0].infProt.cStat,
                        retornoAutorizacao.protNFe[0].infProt.xMotivo);

                if (retornoAutorizacao.protNFe[0].infProt.cStat == 204)
                {
                    erro += "\r\n\r\nClique no botão Serializar Protocolo.";
                }

                return false;
            }

            return true;
        }

        /// <summary>
        ///     Consulta a Situação da NFe
        /// </summary>
        /// <returns>Retorna um objeto da classe RetornoNfeConsultaProtocolo com os dados da Situação da NFe</returns>
        public RetornoNfeConsultaProtocolo NfeConsultaProtocolo(string chave, out string erro)
        {
            erro = string.Empty;
            //var servicoNFe = new ServicosNFe(ConfiguracaoServico.Instancia);

            var retornoConsulta = _servicosNFeInstancia.NfeConsultaProtocolo(chave);

            if (!ValidarRetornoConsultaProtocolo(retornoConsulta.Retorno, out erro))
            {
                return null;
            }

            return retornoConsulta;
        }

        private bool ValidarRetornoConsultaProtocolo(retConsSitNFe retornoConsulta, out string erro)
        {
            erro = string.Empty;
            // A consulta e a via de recuperacao de nota que ficou sem protocolo no
            // sistema: recusar o 120 aqui fecharia tambem essa saida.
            if (!NfeSituacao.Autorizada(retornoConsulta.cStat)
                && retornoConsulta.cStat != 101 /*Cancelamento homologado, como antes*/)
            {
                erro = string.Format("({0}) {1}",
                    retornoConsulta.cStat,
                    retornoConsulta.xMotivo);
                return false;
            }

            if (!NfeSituacao.Autorizada(retornoConsulta.protNFe.infProt.cStat))
            {
                erro = string.Format("({0}) {1}",
                        retornoConsulta.protNFe.infProt.cStat,
                        retornoConsulta.protNFe.infProt.xMotivo);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     Inutiliza uma faixa de números
        /// </summary>
        /// <param name="cnpj"></param>
        /// <param name="ano"></param>
        /// <param name="serie"></param>
        /// <param name="numeroInicial"></param>
        /// <param name="numeroFinal"></param>
        /// <param name="justificativa"></param>
        /// <returns>Retorna um objeto da classe RetornoNfeInutilizacao com o retorno do serviço NfeInutilizacao</returns>
        public RetornoNfeInutilizacao NfeInutilizacao(string cnpj, int ano, int serie,
            int numeroInicial, int numeroFinal, string justificativa, out string erro)
        {
            erro = string.Empty;
            //var servicoNFe = new ServicosNFe(ConfiguracaoServico.Instancia);

            var versaoServico = ServicoNFe.NfeInutilizacao.VersaoServicoParaString(_cfgServico.VersaoNfeInutilizacao);

            var retornoInutilizacao = _servicosNFeInstancia.NfeInutilizacao(cnpj, ano, _cfgServico.ModeloDocumento, serie, numeroInicial, numeroFinal, justificativa);

            if (!ValidarRetornoInutilizacao(retornoInutilizacao.Retorno, out erro))
            {
                return null;
            }

            return retornoInutilizacao;

        }

        private bool ValidarRetornoInutilizacao(retInutNFe retornoInutilizacao, out string erro)
        {
            erro = string.Empty;
            if (retornoInutilizacao.infInut.cStat != 102)
            {
                erro = string.Format("({0}) {1}",
                    retornoInutilizacao.infInut.cStat,
                    retornoInutilizacao.infInut.xMotivo);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Serviço destinado à distribuição de informações resumidas e documentos fiscais eletrônicos de interesse de um ator, seja este pessoa física ou jurídica.
        /// </summary>
        /// <param name="ufAutor">Código da UF do Autor</param>
        /// <param name="documento">CNPJ/CPF do interessado no DF-e</param>
        /// <param name="ultNSU">Último NSU recebido pelo Interessado</param>
        /// <param name="nSU">Número Sequencial Único</param>
        /// <param name="chNFE">Chave eletronica da NF-e</param>
        /// <returns>Retorna um objeto da classe RetornoNfeDistDFeInt com os documentos de interesse do CNPJ/CPF pesquisado</returns>
        public RetornoNfeDistDFeInt DistribuicaoDocumentosFiscais(string ufAutor, string documento, out string erro, string ultNSU = "0", string nSU = "0", string chNFE = "")
        {
            erro = string.Empty;
            //var servicoNFe = new ServicosNFe(ConfiguracaoServico.Instancia);

            var retornoConsulta = _servicosNFeInstancia.NfeDistDFeInteresse(ufAutor, documento, ultNSU, nSU, chNFE);

            // O retorno vai inteiro para quem chamou, inclusive quando o cStat nao e 138: e nele que
            // moram o codigo, o motivo e o par ultNSU/maxNSU. Devolver null obrigava o chamador a
            // classificar a resposta procurando o numero dentro da mensagem de erro - e e essa
            // classificacao que decide o bloqueio de 60 minutos por CNPJ da NT 2014.002.
            ValidarRetornoDistribuicaoDocumentosFiscais(retornoConsulta?.Retorno, out erro);

            return retornoConsulta;
        }

        private bool ValidarRetornoDistribuicaoDocumentosFiscais(retDistDFeInt retornoConsulta, out string erro)
        {
            erro = string.Empty;
            if (retornoConsulta == null)
            {
                erro = "Sem retorno do serviço de Distribuição de DF-e.";
                return false;
            }

            if (retornoConsulta.cStat != 138)
            {
                erro = string.Format("({0}) {1}",
                    retornoConsulta.cStat,
                    retornoConsulta.xMotivo);
                return false;
            }

            return true;
        }

        public RetornoLoteSuframa GerarArquivoLoteSuframa(Suframa suframa, out string erro)
        {
            var notasFiscais = new List<loteNotaFiscal>();
            suframa.ChavesAcessoNFes.ForEach(nfe => notasFiscais.Add(new loteNotaFiscal() { chaveAcesso = nfe, txZero = false }));

            erro = string.Empty;

            return _servicosNFeInstancia.NFeGerarArquivoLoteSuframa(
                dataEmissao: suframa.DataEmissao,
                destinatarioCNPJ: suframa.DestinatarioCNPJ,
                transportadoraCNPJ: suframa.TransportadoraCNPJ,
                destinatarioInscricaoSuframa: suframa.DestinatarioInscricaoSuframa,
                chavesAcessoNFes: notasFiscais,
                numeroLoteSuframa: suframa.NumeroLoteSuframa,
                ufDestino: suframa.UfDestino.ToString(),
                ufOrigem: suframa.UfOrigem.ToString()
                );
        }

        public void Dispose()
        {
            _servicosNFe?.Dispose();
            _servicosNFe = null;
        }
    }
}
