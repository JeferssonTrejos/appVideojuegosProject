# Plan de Integración de PayPal (sin NuGet — solo HttpClient)

En lugar de usar el paquete `PayPalCheckoutSdk`, se llama directamente
a la **REST API v2 de PayPal** usando `HttpClient` y `System.Text.Json`,
que ya vienen incluidos en .NET 8 sin instalar nada extra.

---

## Flujo completo (3 pasos desde el usuario)

```
1. Usuario hace clic en "Comprar" en la tarjeta del juego
2. PayPal abre su pantalla de pago con el precio del juego
3. Usuario aprueba → regresa a la app → compra guardada en BD
```

---

## Endpoints de la API de PayPal que se usarán

| Propósito            | Método | URL (sandbox)                                                           |
| -------------------- | ------ | ----------------------------------------------------------------------- |
| Obtener access token | POST   | `https://api-m.sandbox.paypal.com/v1/oauth2/token`                      |
| Crear orden          | POST   | `https://api-m.sandbox.paypal.com/v2/checkout/orders`                   |
| Capturar pago        | POST   | `https://api-m.sandbox.paypal.com/v2/checkout/orders/{orderId}/capture` |

Para producción, reemplazar `api-m.sandbox.paypal.com` por `api-m.paypal.com`.

---

## Fase 1 — Credenciales

1. Crear una app en [developer.paypal.com](https://developer.paypal.com) en modo **sandbox**.
2. Obtener el **Client ID** y el **Client Secret**.
3. Guardarlos en `appsettings.json`. **Nunca** hardcodearlos en el código.

```json
"PayPal": {
  "ClientId": "TU_CLIENT_ID",
  "ClientSecret": "TU_CLIENT_SECRET",
  "BaseUrl": "https://api-m.sandbox.paypal.com"
}
```

---

## Fase 2 — Registrar `HttpClient` en `Program.cs`

Registrar un `HttpClient` con nombre `"PayPal"` apuntando a la URL base de PayPal.
Esto permite inyectarlo en el controlador sin instanciar `HttpClient` manualmente.

---

## Fase 3 — Crear un servicio `PayPalService`

Para mantener el controlador limpio, toda la lógica de comunicación con PayPal
va en una clase separada `PayPalService`. Esta clase tiene **3 métodos**:

### 3.1 `GetAccessTokenAsync()`

- Hace POST a `/v1/oauth2/token`
- Usa autenticación **Basic** (Base64 de `ClientId:ClientSecret`)
- Envía el body `grant_type=client_credentials` como `application/x-www-form-urlencoded`
- Retorna el `access_token` como string

### 3.2 `CreateOrderAsync(decimal monto, string returnUrl, string cancelUrl)`

- Primero llama a `GetAccessTokenAsync()` para obtener el token
- Hace POST a `/v2/checkout/orders` con el body en JSON:
  - `intent`: `"CAPTURE"`
  - `purchase_units`: array con el `amount` (valor y moneda, ej. `"USD"`)
  - `application_context`: contiene `return_url` y `cancel_url`
- Retorna la URL de aprobación que viene dentro del array `links` con `rel: "approve"`

### 3.3 `CaptureOrderAsync(string orderId)`

- Primero llama a `GetAccessTokenAsync()` para obtener el token
- Hace POST a `/v2/checkout/orders/{orderId}/capture` con body vacío
- Retorna el objeto con el estado (`COMPLETED`) y el `id` de la transacción

---

## Fase 4 — Completar el `PaypalController`

Son exactamente **3 acciones**:

| Acción                          | Método HTTP | Descripción                                                                                                                                                   |
| ------------------------------- | ----------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `CreateOrder(int videojuegoId)` | POST        | Busca el juego en BD, llama a `PayPalService.CreateOrderAsync()` con el precio, y redirige al usuario a la URL de aprobación de PayPal.                       |
| `CaptureOrder(string token)`    | GET         | PayPal redirige aquí tras la aprobación. Llama a `PayPalService.CaptureOrderAsync()`, guarda `Compra` + `DetalleCompra` en BD y redirige a la vista de éxito. |
| `Cancel()`                      | GET         | PayPal redirige aquí si el usuario cancela. Redirige al catálogo sin guardar nada.                                                                            |

> **Nota:** El parámetro `token` que llega en `CaptureOrder` es el `orderId`
> que PayPal agrega automáticamente como query string al hacer la redirección
> a la `return_url`. Ejemplo: `/Paypal/CaptureOrder?token=ABC123&PayerID=XYZ`.

---

## Fase 5 — Modificar las tarjetas de juego

En las siguientes vistas, agregar un botón **"Comprar"** en cada tarjeta
que haga POST a `Paypal/CreateOrder` enviando el `Id` del juego:

- `Views/Home/Index.cshtml`
- `Views/Videojuegos/Index.cshtml`
- `Views/Videojuegos/LatestVideogames.cshtml`
- `Views/Videojuegos/PromoVideogames.cshtml`

---

## Fase 6 — Vistas nuevas del `PaypalController`

Solo se necesita **1 vista**:

1. **`Views/Paypal/Success.cshtml`** — Muestra el nombre del juego, el monto pagado y el código de transacción.
2. La cancelación redirige directamente al catálogo, sin vista propia.

---

## Fase 7 — BD: aprovechar los modelos existentes

| Campo en `DetalleCompra` | Valor a guardar                                   |
| ------------------------ | ------------------------------------------------- |
| `VideoJuegosId`          | Id del juego comprado                             |
| `cantidad`               | `1`                                               |
| `total`                  | `Videojuego.Precio`                               |
| `codigoTransaccion`      | El `id` que devuelve el JSON de captura de PayPal |
| `estadoCompra`           | `"COMPLETED"`                                     |
| `fechaHoraTransaccion`   | `DateTime.UtcNow` al momento de capturar          |
| `idCompra`               | Id del registro `Compra` creado                   |

El registro `Compra` se crea con el `UsuarioId` de la sesión activa y la `FechaCompra` actual.

---

## Orden de implementación sugerido

```
1. Credenciales en appsettings.json
2. Registrar HttpClient con nombre "PayPal" en Program.cs
3. Crear clase PayPalService con los 3 métodos:
   a. GetAccessTokenAsync
   b. CreateOrderAsync
   c. CaptureOrderAsync
4. Registrar PayPalService en Program.cs (AddScoped)
5. Completar PaypalController:
   a. CreateOrder  →  llama a PayPalService y redirige al usuario
   b. CaptureOrder →  captura el pago y guarda en BD
   c. Cancel       →  redirige al catálogo
6. Crear vista Views/Paypal/Success.cshtml
7. Agregar botón "Comprar" en las tarjetas de juego
8. Probar con cuentas sandbox de PayPal
9. Cambiar BaseUrl a "https://api-m.paypal.com" para producción
```

---

## URLs de retorno que PayPal necesita

Al crear la orden, se deben indicar estas dos URLs en el body del request:

| Campo        | URL                                         | Cuándo la usa PayPal                    |
| ------------ | ------------------------------------------- | --------------------------------------- |
| `return_url` | `https://tudominio.com/Paypal/CaptureOrder` | Cuando el usuario **aprueba** el pago   |
| `cancel_url` | `https://tudominio.com/Paypal/Cancel`       | Cuando el usuario **cancela** en PayPal |

> En desarrollo local usar `https://localhost:PUERTO/Paypal/CaptureOrder`.

---

## Ventajas de este enfoque vs. el paquete NuGet

| Aspecto                    | Con NuGet                             | Con HttpClient directo                  |
| -------------------------- | ------------------------------------- | --------------------------------------- |
| Dependencias externas      | 1 paquete adicional                   | Ninguna (todo es .NET nativo)           |
| Control sobre los requests | Limitado por el SDK                   | Total                                   |
| Compatibilidad futura      | Depende del mantenimiento del paquete | Depende solo de la API de PayPal        |
| Transparencia              | El SDK abstrae los detalles           | Se ve exactamente qué se envía y recibe |
