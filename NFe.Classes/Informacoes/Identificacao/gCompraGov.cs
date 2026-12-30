using System.Collections.Generic;
using System.Xml.Serialization;
using NFe.Classes.Informacoes.Identificacao.Tipos;

namespace NFe.Classes.Informacoes.Identificacao
{
    /// <summary>
    /// BB01 - Grupo de Compras Governamentais.
    /// </summary>
    public class gCompraGov
    {
        private decimal _pRedutor;

        /// <summary>BB02 - Tipo de ente governamental.</summary>
        public TipoEnteGov tpEnteGov { get; set; }

        /// <summary>BB03 - Percentual de redução da alíquota em compra governamental,
        /// conforme o art. 472/370 da LC 214/2025.</summary>
        public decimal pRedutor
        {
            get => _pRedutor.Arredondar(4);
            set => _pRedutor = value.Arredondar(4);
        }

        /// <summary>BB04 - Tipo de operação com o ente governamental.</summary>
        public TipoOperGov tpOperGov { get; set; }

        // BB05 (NT 2025.002 v1.36): chaves de acesso dos documentos anteriores da mesma operação com o ente
        // governamental, de 0 a 99. Obrigatória no tpOperGov 2 e 3 (rejeições 1196 e 1198) e proibida no 1 e no 4
        // (1195 e 1199). Nula ou vazia não é serializada.
        [XmlElement("refDFeAnt")]
        public List<string> refDFeAnt { get; set; }
    }
}
