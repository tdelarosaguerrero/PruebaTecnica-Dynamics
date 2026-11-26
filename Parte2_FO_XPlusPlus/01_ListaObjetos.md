# Lista de Objetos AOT

**Modelo:** XYZPurchReview

## EDTs
- `XYZPurchReviewMinAmount` - extiende AmountMST
- `XYZPurchReviewMaxDays` - extiende Days
- `XYZPurchReviewJustification` - String 250

## Enum
- `XYZPurchReviewStatus`: NotRequired(0), Pending(1), Approved(2), Rejected(3)

## Extensiones de tabla
- `PurchParameters.XYZPurchReview` -> XYZReviewMinAmount, XYZReviewMaxDays
- `PurchTable.XYZPurchReview` -> XYZReviewJustification, XYZReviewStatus

## Tabla nueva
- `XYZPurchReviewAlertLog` - bitacora de alertas

## Extensiones de formulario
- `PurchParameters.XYZPurchReview`
- `PurchTable.XYZPurchReview`

## Data Entity
- `XYZPurchReviewEntity`

## Clases
- `XYZPurchTable_Extension` - CoC
- `XYZPurchReviewAlertContract`
- `XYZPurchReviewAlertService`
- `XYZPurchReviewAlertController`
- `XYZPurchReviewValidationTest`

## Seguridad
- `XYZPurchReviewApprovePrivilege`
- `XYZPurchReviewMaintainDuty`
- `XYZPurchReviewerRole`

## Etiquetas
Archivo: `XYZPurchReview.en-us.label.txt`
