# Data Entity

**Nombre:** PurchaseOrderReview / PurchaseOrderReviews
**IsPublic:** Yes
**Data Source:** PurchTable

## Campos
| Campo Entity | Campo Tabla | Editable |
|--------------|-------------|----------|
| PurchaseOrderNumber | PurchId | No |
| ReviewStatus | XYZReviewStatus | Si |
| ReviewJustification | XYZReviewJustification | Si |
| DataAreaId | DataAreaId | No |

**Llave:** PurchaseOrderNumber + DataAreaId

### Ejemplo PATCH:
```
/data/PurchaseOrderReviews(PurchaseOrderNumber='PO-000123',DataAreaId='usmf')
{
    "ReviewStatus": "Approved",
    "ReviewJustification": "Aprobado por gerencia"
}
```

---

# Seguridad

## Arbol
```
ROL: XYZPurchReviewerRole
    -> DEBER: XYZPurchReviewMaintainDuty
        -> PRIVILEGIO: XYZPurchReviewApprovePrivilege
            -> PurchTable (Form) = Read
            -> XYZPurchReviewEntity = Update
```

## Segregacion de funciones
Conflicto `XYZPurchCreateVsReviewConflict` entre:
- PurchaseOrderMaintain
- XYZPurchReviewMaintainDuty

**Severidad:** Error

El que crea la OC no puede aprobar su revision.
