using System.Xml.Serialization;

namespace NFe.Classes.Informacoes.Detalhe.Tributacao
{
    public class gCBS
    {
        private decimal _pGBS;
        private decimal _vGBS;

        // UB37
        [XmlElement(Order = 1)]
        public decimal pCBS
        {
            get => _pGBS.Arredondar(4);
            set => _pGBS = value.Arredondar(4);
        }

        [XmlElement(Order = 2)]
        public int? indTransicao408 { get; set; }

        public bool ShouldSerializeindTransicao408() => indTransicao408.HasValue;

        // UB40
        [XmlElement(Order = 3)]
        public gDif gDif { get; set; }

        // UB43
        [XmlElement(Order = 4)]
        public gDevTrib gDevTrib { get; set; }

        // UB45
        [XmlElement(Order = 5)]
        public gRed gRed { get; set; }

        /// <summary>
        /// UB66a - Grupo de operações em áreas incentivadas (ALC/ZFM) com alíquota zero da CBS.
        /// <para>Order 6 porque o upstream acrescentou o indTransicao408 no Order 2 e empurrou
        /// gDif, gDevTrib e gRed: o grupo continua entre o gRed (UB45) e o vCBS (UB67), que é
        /// a ordem do leiaute. Order repetido não dá erro de compilação - o XmlSerializer
        /// lança "Os valores de 'Order' devem ser exclusivos" ao montar QUALQUER NF-e com
        /// IBS/CBS, em runtime.</para>
        /// </summary>
        [XmlElement(Order = 6)]
        public gALCZFMCBS gALCZFMCBS { get; set; }

        // UB67
        [XmlElement(Order = 7)]
        public decimal vCBS
        {
            get => _vGBS.Arredondar(2);
            set => _vGBS = value.Arredondar(2);
        }
    }
}
