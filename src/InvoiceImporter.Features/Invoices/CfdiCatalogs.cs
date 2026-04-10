namespace InvoiceImporter.Features.Invoices;

internal static class CfdiCatalogs
{
    public static string VoucherTypeName(string code) => code switch
    {
        "I" => "Ingreso",
        "E" => "Egreso",
        "T" => "Traslado",
        "N" => "Nómina",
        "P" => "Pago",
        _ => code
    };

    public static string PaymentMethodName(string code) => code switch
    {
        "01" => "Efectivo",
        "02" => "Cheque nominativo",
        "03" => "Transferencia electrónica de fondos",
        "04" => "Tarjeta de crédito",
        "05" => "Monedero electrónico",
        "06" => "Dinero electrónico",
        "08" => "Vales de despensa",
        "12" => "Dación en pago",
        "13" => "Pago por subrogación",
        "14" => "Pago por consignación",
        "15" => "Condonación",
        "17" => "Compensación",
        "23" => "Novación",
        "24" => "Confusión",
        "25" => "Remisión de deuda",
        "26" => "Prescripción o caducidad",
        "27" => "A satisfacción del acreedor",
        "28" => "Tarjeta de débito",
        "29" => "Tarjeta de servicios",
        "30" => "Aplicación de anticipos",
        "31" => "Intermediario pagos",
        "99" => "Por definir",
        _ => code
    };

    public static string PaymentSchemeName(string code) => code switch
    {
        "PUE" => "Pago en una sola exhibición",
        "PPD" => "Pago en parcialidades o diferido",
        _ => code
    };

    public static string TaxRegimeName(string code) => code switch
    {
        "601" => "General de Ley Personas Morales",
        "603" => "Personas Morales con Fines no Lucrativos",
        "605" => "Sueldos y Salarios e Ingresos Asimilados a Salarios",
        "606" => "Arrendamiento",
        "607" => "Régimen de Enajenación o Adquisición de Bienes",
        "608" => "Demás ingresos",
        "610" => "Residentes en el Extranjero sin Establecimiento Permanente en México",
        "611" => "Ingresos por Dividendos (socios y accionistas)",
        "612" => "Personas Físicas con Actividades Empresariales y Profesionales",
        "614" => "Ingresos por intereses",
        "615" => "Régimen de los ingresos por obtención de premios",
        "616" => "Sin obligaciones fiscales",
        "620" => "Sociedades Cooperativas de Producción que optan por diferir sus ingresos",
        "621" => "Incorporación Fiscal",
        "622" => "Actividades Agrícolas, Ganaderas, Silvícolas y Pesqueras",
        "623" => "Opcional para Grupos de Sociedades",
        "624" => "Coordinados",
        "625" => "Régimen de las Actividades Empresariales con ingresos a través de Plataformas Tecnológicas",
        "626" => "Régimen Simplificado de Confianza",
        _ => code
    };

    public static string CfdiUsageName(string code) => code switch
    {
        "G01" => "Adquisición de mercancias",
        "G02" => "Devoluciones, descuentos o bonificaciones",
        "G03" => "Gastos en general",
        "I01" => "Construcciones",
        "I02" => "Mobilario y equipo de oficina por inversiones",
        "I03" => "Equipo de transporte",
        "I04" => "Equipo de computo y accesorios",
        "I05" => "Dados, troqueles, moldes, matrices y herramental",
        "I06" => "Comunicaciones telefónicas",
        "I07" => "Comunicaciones satelitales",
        "I08" => "Otra maquinaria y equipo",
        "D01" => "Honorarios médicos, dentales y gastos hospitalarios",
        "D02" => "Gastos médicos por incapacidad o discapacidad",
        "D03" => "Gastos funerales",
        "D04" => "Donativos",
        "D05" => "Intereses reales efectivamente pagados por créditos hipotecarios",
        "D06" => "Aportaciones voluntarias al SAR",
        "D07" => "Primas por seguros de gastos médicos",
        "D08" => "Gastos de transportación escolar obligatoria",
        "D09" => "Depósitos en cuentas para el ahorro, primas que tengan como base planes de pensiones",
        "D10" => "Pagos por servicios educativos (colegiaturas)",
        "S01" => "Sin efectos fiscales",
        "CP01" => "Pagos",
        "CN01" => "Nómina",
        _ => code
    };

    public static string ExportName(string code) => code switch
    {
        "01" => "No aplica",
        "02" => "Definitiva",
        "03" => "Temporal",
        "04" => "Con causa de exportación",
        _ => code
    };

    public static string TaxName(string code) => code switch
    {
        "001" => "ISR",
        "002" => "IVA",
        "003" => "IEPS",
        _ => code
    };

    public static string TaxObjectName(string code) => code switch
    {
        "01" => "No es objeto de impuesto",
        "02" => "Sí es objeto de impuesto",
        "03" => "Sí es objeto del impuesto y no obligado al desglose",
        "04" => "Sí es objeto del impuesto y no causa impuesto",
        _ => code
    };

    public static string CurrencyName(string code) => code switch
    {
        "MXN" => "Peso mexicano",
        "USD" => "Dólar americano",
        "EUR" => "Euro",
        "XXX" => "Sin moneda definida",
        _ => code
    };
}
