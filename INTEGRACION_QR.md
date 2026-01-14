# Integración de Códigos QR - Opciones de Implementación

## Resumen del Problema
Necesidad de integrar códigos QR con la aplicación de gestión de talonarios existente. El flujo deseado es:
1. Aplicación WPF abierta en PC (caja del evento)
2. App móvil escanea código QR del ticket físico
3. Comunicación automática móvil → PC
4. Aplicación PC filtra y carga el talonario correspondiente

## Opciones de Implementación

### 1. Servidor Web Local (⭐ RECOMENDADA)
**Cómo funciona**: La aplicación WPF levanta un pequeño servidor web local (ej: `http://localhost:8080`)

**Flujo**:
```
App móvil escanea QR → HTTP POST al servidor local → App PC filtra automáticamente
```

**Ventajas**:
- ✅ Funciona sin conexión a internet
- ✅ Fácil de implementar con ASP.NET Core Minimal API
- ✅ Seguro (solo red local)
- ✅ Respuesta inmediata
- ✅ Compatible con cualquier app móvil que haga HTTP requests

**Implementación**:
- Integrar ASP.NET Core Minimal API en la aplicación WPF
- Endpoint: `POST /api/scan-qr` 
- Puerto configurable en `appsettings.json`

**Código QR sugerido**:
```json
{
  "code": 12345,
  "type": "ticket"
}
```

---

### 2. SignalR Hub Local
**Cómo funciona**: Similar al servidor web pero con comunicación bidireccional en tiempo real

**Ventajas**:
- ✅ Comunicación bidireccional (PC puede enviar respuesta al móvil)
- ✅ Conexión persistente
- ✅ Notificaciones en tiempo real
- ✅ Ideal si necesitas feedback del PC hacia el móvil

**Desventajas**:
- ❌ Más complejo de implementar
- ❌ Requiere manejo de conexiones

**Cuándo usarla**: Si necesitas que el PC confirme al móvil que encontró el ticket o envíe información adicional.

---

### 3. Base de Datos Compartida
**Cómo funciona**: App móvil inserta código QR en tabla temporal → App PC hace polling cada X segundos

**Implementación**:
```sql
CREATE TABLE QrScanRequests (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TicketCode INT NOT NULL,
    ScanTime DATETIME2 NOT NULL DEFAULT GETDATE(),
    Processed BIT NOT NULL DEFAULT 0
)
```

**Ventajas**:
- ✅ Usa infraestructura existente (SQL Server)
- ✅ Persistente (no se pierde si hay desconexión temporal)
- ✅ Fácil de auditar

**Desventajas**:
- ❌ Menos eficiente (polling constante)
- ❌ Delay en la respuesta
- ❌ Requiere acceso a la BD desde el móvil

---

### 4. Archivo Compartido + FileSystemWatcher
**Cómo funciona**: App móvil escribe código a archivo → App PC detecta cambios automáticamente

**Implementación**:
```csharp
// App móvil escribe a: C:\temp\qr_scans.txt
// App PC usa FileSystemWatcher para detectar cambios
```

**Ventajas**:
- ✅ Muy simple de implementar
- ✅ Sin dependencias de red
- ✅ Funciona en el mismo dispositivo o red compartida

**Desventajas**:
- ❌ Requiere carpeta compartida accesible desde móvil
- ❌ Menos elegante
- ❌ Problemas potenciales con permisos de archivos

---

### 5. UDP Broadcast (Red Local)
**Cómo funciona**: App móvil envía mensaje UDP broadcast → App PC escucha en puerto específico

**Ventajas**:
- ✅ No requiere conocer IP específica del PC
- ✅ Muy rápido
- ✅ Funciona en red local

**desventajas**:
- ❌ UDP no garantiza entrega
- ❌ Puede ser bloqueado por firewalls
- ❌ Solo funciona en misma red local

---

## Implementación Recomendada

### Estructura del Código QR
```json
{
  "code": 12345,
  "type": "ticket"
}
```

O más simple:
```
12345
```

### Integración con Sistema Existente
1. **Reutilizar búsqueda actual**: Usar `ExecuteSearchAsync()` con `TipoBusqueda.Code`
2. **Feedback visual**: Mostrar notificación cuando se detecte QR escaneado
3. **Configuración**: Puerto y habilitación del servicio en `appsettings.json`

### Dependencias Necesarias
```xml
<PackageReference Include="Microsoft.AspNetCore.App" />
```

### Flujo de la App Móvil
```csharp
// Pseudocódigo app móvil
var qrData = ScanQrCode();
var ticketCode = ExtractTicketCode(qrData);

var httpClient = new HttpClient();
var response = await httpClient.PostAsJsonAsync(
    "http://192.168.1.100:8080/api/scan-qr", 
    new { code = ticketCode }
);
```

## Consideraciones Técnicas

### Seguridad
- Validar códigos QR antes de procesar
- Limite de rate limiting para prevenir spam
- Solo aceptar conexiones de red local

### Configuración de Red
- El PC y móvil deben estar en la misma red
- Configurar firewall para permitir puerto elegido
- Obtener IP local del PC dinámicamente

### Manejo de Errores
- Timeout en requests
- Reintentos automáticos
- Logs detallados para debugging

## Conclusión
La **opción 1 (Servidor Web Local)** es la más equilibrada entre simplicidad, eficiencia y mantenibilidad. Permite una implementación gradual y es compatible con prácticamente cualquier tecnología móvil.