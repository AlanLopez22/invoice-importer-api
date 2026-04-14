using System.Text;

namespace InvoiceImporter.Tests.Invoices;

/// <summary>Builds minimal but valid CFDI 4.0 XML for testing.</summary>
internal static class CfdiXmlBuilder
{
    internal const string ValidUuid = "076AAAB6-25AE-4F50-A4FA-91D01B6915A1";

    internal static byte[] Build(
        string uuid = ValidUuid,
        string version = "4.0",
        string fecha = "2024-05-09T07:53:04",
        string fechaTimbrado = "2024-05-09T07:53:51",
        string subTotal = "1400.00",
        string total = "1624.00",
        string moneda = "MXN",
        string tipoComprobante = "I",
        string metodoPago = "PUE",
        string formaPago = "01",
        string lugarExpedicion = "85170",
        string rfcEmisor = "LOMG561212R12",
        string nombreEmisor = "AFINACIONES DE OBREGON",
        string regimenFiscalEmisor = "621",
        string rfcReceptor = "AASL851020DF2",
        string nombreReceptor = "LUIS ENRIQUE ARAIZA SPILLER",
        string domicilioFiscalReceptor = "85170",
        string regimenFiscalReceptor = "621",
        string usoCfdi = "G03",
        bool includeConcepto = true,
        bool includeTimbre = true)
    {
        var concepto = includeConcepto ? """
            <cfdi:Concepto ClaveProdServ="78181500" Cantidad="1" ClaveUnidad="E48"
                Unidad="Unidad de servicio"
                Descripcion="CORREGIR CIRCUITO DE INYECTOR NUMERO 2"
                ValorUnitario="1400.00" Importe="1400.00" ObjetoImp="02">
              <cfdi:Impuestos>
                <cfdi:Traslados>
                  <cfdi:Traslado Base="1400.00" Impuesto="002" TipoFactor="Tasa"
                      TasaOCuota="0.160000" Importe="224.00"/>
                </cfdi:Traslados>
              </cfdi:Impuestos>
            </cfdi:Concepto>
            """ : string.Empty;

        var timbre = includeTimbre ? $"""
            <cfdi:Complemento>
              <tfd:TimbreFiscalDigital xmlns:tfd="http://www.sat.gob.mx/TimbreFiscalDigital"
                  xsi:schemaLocation="http://www.sat.gob.mx/TimbreFiscalDigital"
                  Version="1.1"
                  UUID="{uuid}"
                  FechaTimbrado="{fechaTimbrado}"
                  RfcProvCertif="SAT970701NN3"
                  NoCertificadoSAT="00001000000504465028"
                  SelloCFD="CFDI_SEAL_VALUE"
                  SelloSAT="SAT_SEAL_VALUE"/>
            </cfdi:Complemento>
            """ : string.Empty;

        var xml = $"""
            <?xml version="1.0" encoding="utf-8"?>
            <cfdi:Comprobante
                xmlns:cfdi="http://www.sat.gob.mx/cfd/4"
                xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
                Version="{version}"
                Fecha="{fecha}"
                FormaPago="{formaPago}"
                MetodoPago="{metodoPago}"
                SubTotal="{subTotal}"
                Total="{total}"
                Moneda="{moneda}"
                TipoDeComprobante="{tipoComprobante}"
                LugarExpedicion="{lugarExpedicion}"
                Exportacion="01"
                NoCertificado="00001000000701097867"
                Sello="CFDI_SEAL_VALUE">
              <cfdi:Emisor Rfc="{rfcEmisor}" Nombre="{nombreEmisor}" RegimenFiscal="{regimenFiscalEmisor}"/>
              <cfdi:Receptor Rfc="{rfcReceptor}" Nombre="{nombreReceptor}"
                  DomicilioFiscalReceptor="{domicilioFiscalReceptor}"
                  RegimenFiscalReceptor="{regimenFiscalReceptor}"
                  UsoCFDI="{usoCfdi}"/>
              <cfdi:Conceptos>
                {concepto}
              </cfdi:Conceptos>
              {timbre}
            </cfdi:Comprobante>
            """;

        return Encoding.UTF8.GetBytes(xml);
    }
}
