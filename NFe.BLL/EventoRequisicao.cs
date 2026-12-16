using NFe.Classes.Servicos.Tipos;
using System;
using System.Collections.Generic;

namespace NFe.BLL
{
    /// <summary>
    /// Um item de evento: o mesmo tipo serve a todos os grupos por item do leiaute
    /// (<c>gPerecimento</c>, <c>gConsumo</c>, <c>gItemNaoFornecido</c>, <c>gImobilizacao</c>,
    /// <c>gConsumoComb</c>, <c>gCredito</c> e <c>gCredPresOper</c>), porque a diferenca entre eles e
    /// so o nome da tag de quantidade e de unidade. Quem traduz para o grupo certo e o
    /// <see cref="OperacoesNFe.RecepcaoEventoGenerico"/>.
    /// </summary>
    public class EventoRequisicaoItem
    {
        /// <summary>Numero do item na NF-e de origem (<c>nItem</c>).</summary>
        public int Numero { get; set; }

        public decimal Quantidade { get; set; }

        public string Unidade { get; set; }

        /// <summary>Base de calculo, quando o grupo a pede (<c>vBCCredPres</c>).</summary>
        public decimal BaseCalculo { get; set; }

        public decimal ValorIBS { get; set; }

        public decimal ValorCBS { get; set; }

        public decimal PercentualIBS { get; set; }

        public decimal PercentualCBS { get; set; }

        /// <summary>Codigo auxiliar do grupo (hoje o <c>cCredPres</c> do credito presumido).</summary>
        public string Codigo { get; set; }
    }

    /// <summary>
    /// O que <see cref="OperacoesNFe.RecepcaoEventoGenerico"/> precisa para transmitir qualquer um dos
    /// eventos do leiaute. Um tipo so, porque cada evento usa apenas o que lhe diz respeito: o metodo
    /// do <c>NFe.Servicos</c> escolhido e que define quais campos entram no XML.
    /// <para>Fica aqui, e nao no consumidor, porque a dependencia e <c>consumidor -&gt; NFe.BLL</c>:
    /// esta camada nao pode enxergar o tipo de quem a chama.</para>
    /// </summary>
    public class EventoRequisicao
    {
        public int IdLote { get; set; }

        public int SequenciaEvento { get; set; }

        /// <summary>Chave de acesso de 44 posicoes do documento a que o evento se refere.</summary>
        public string ChaveAcesso { get; set; }

        /// <summary>CPF ou CNPJ do autor do evento.</summary>
        public string CpfCnpjAutor { get; set; }

        /// <summary>
        /// <c>tpEvento</c> do evento que esta sendo emitido. Os valores de <see cref="NFeTipoEvento"/> sao
        /// os proprios numeros do leiaute, entao o enum e o codigo - sem conversao e sem texto solto.
        /// </summary>
        public NFeTipoEvento CodigoEvento { get; set; }

        /// <summary><c>xJust</c>: cancelamento, desconhecimento, operacao nao realizada.</summary>
        public string Justificativa { get; set; }

        /// <summary>
        /// Texto livre do evento: o <c>xCorrecao</c> da carta de correcao e, no cancelamento por
        /// substituicao, a chave de acesso da NF-e substituta.
        /// </summary>
        public string Texto { get; set; }

        /// <summary>
        /// <c>nProtEvento</c> do evento a ser cancelado ou estornado, e tambem o protocolo da
        /// autorizacao no cancelamento da propria nota.
        /// </summary>
        public string ProtocoloEvento { get; set; }

        /// <summary><c>tpEventoAut</c>: o evento autorizado que o 110001 cancela.</summary>
        public NFeTipoEvento CodigoEventoCancelado { get; set; }

        /// <summary>Data que o evento pede (hoje so a nova previsao de entrega, 112150).</summary>
        public DateTime? DataInformada { get; set; }

        /// <summary><c>indAceitacao</c> dos eventos de manifestacao da reforma tributaria.</summary>
        public bool Aceita { get; set; }

        public List<EventoRequisicaoItem> Itens { get; set; } = new List<EventoRequisicaoItem>();
    }
}
