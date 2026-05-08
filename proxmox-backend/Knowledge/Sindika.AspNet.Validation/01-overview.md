# Sindika.AspNet.Validation — Library Overview

## Introduction

**Sindika.AspNet.Validation** is an internal ASP.NET Core validation library developed by PT Sinergi Dimensi Informatika. It provides a comprehensive, extensible validation framework for APIs, including custom validation attributes, input validators, middleware, action filters, model binders, and structured error responses.

- **Package ID**: `Sindika.AspNet.Validation`
- **Version**: 1.2.3
- **Target Framework**: .NET 9.0
- **License**: MIT
- **NuGet Source**: Internal / GitLab

## Key Features

| Feature                         | Description                                                                                                                                                               |
| ------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **61 Validation Attributes**    | Custom `ValidationAttribute` subclasses across 8 categories: General, String, Number, DateTime, IP Address, URL, Location, Phone                                          |
| **Input Validation Middleware** | `InputValidationMiddleware` validates HTTP request headers and body before reaching controllers                                                                           |
| **Model State Action Filter**   | `ValidateModelStateFilter` intercepts invalid model state and returns structured JSON error responses                                                                     |
| **Input Validators**            | `ContentTypeValidator` and `JsonFormatValidator` validate request content type and JSON format                                                                            |
| **Input-Format Validators**     | 29 validators for security (XSS, SQL Injection, Command Injection, Path Traversal), content structure, encoding, file upload, protocol, request context, and request size |
| **DateTime Model Binders**      | Custom `DateTimeModelBinder` and `DateTimeModelBinderProvider` for strict ISO 8601 DateTime parsing                                                                       |
| **JSON DateTime Formatter**     | `JsonDateTimeInputFormatter` for custom DateTime format handling in JSON request bodies                                                                                   |
| **Structured Error Responses**  | Standardized `ValidationErrorResponse` with field-level, form-level, and input-level error details                                                                        |
| **Security Regex Helpers**      | Precompiled regex patterns for detecting SQL Injection, XSS, Command Injection, and Path Traversal                                                                        |

## Architecture Overview

```
Sindika.AspNet.Validation
├── src/
│   ├── Common/
│   │   └── Interfaces/
│   │       ├── IValidator.cs            # Base validator interface (HttpContext-level)
│   │       ├── IInputValidator.cs       # Input validator interface (headers + body)
│   │       ├── IFieldValidator.cs       # Reserved for field validation
│   │       └── IFormValidator.cs        # Reserved for form validation
│   ├── Configuration/
│   │   ├── ValidationSettings.cs        # Root configuration class
│   │   └── InputValidatorsConfiguration.cs  # Input validator settings
│   └── Validation/
│       ├── ActionFilter/
│       │   └── ValidateModelStateFilter.cs  # Model state validation filter
│       ├── Attributes/                  # 61 validation attributes (8 categories)
│       │   ├── DateTime/               # 1 attribute
│       │   ├── General/                # 6 attributes
│       │   ├── IpAddress/              # 11 attributes
│       │   ├── Location/               # 3 attributes
│       │   ├── Number/                 # 11 attributes
│       │   ├── Phone/                  # 2 attributes
│       │   ├── String/                 # 18 attributes
│       │   └── URL/                    # 9 attributes
│       ├── Binders/
│       │   ├── DateTimeModelBinder.cs
│       │   └── DateTimeModelBinderProvider.cs
│       ├── Extensions/
│       │   └── ServiceCollectionExtensions.cs  # AddValidation() extension
│       ├── Formatters/
│       │   └── JsonDateTimeInputFormatter.cs
│       ├── Helper/
│       │   ├── HttpRequestHelper.cs     # Request body caching & JSON parsing
│       │   ├── SecurityRegexHelper.cs   # Precompiled security regex patterns
│       │   └── ValidationHelper.cs      # Data type validation helper
│       ├── Middleware/
│       │   └── InputValidationMiddleware.cs  # HTTP request validation middleware
│       ├── Models/                      # 8 error/response model classes
│       │   ├── FieldError.cs
│       │   ├── FormError.cs
│       │   ├── GroupedFieldError.cs
│       │   ├── InputError.cs
│       │   ├── ValidationError.cs
│       │   ├── ValidationErrorDetails.cs
│       │   ├── ValidationErrorResponse.cs
│       │   └── ValidationResponse.cs
│       └── Validators/
│           ├── Field/
│           │   └── MandatoryValidator.cs
│           ├── Input/
│           │   ├── ContentTypeValidator.cs
│           │   └── JsonFormatValidator.cs
│           └── Input-Format/           # 29 validators (9 sub-categories)
│               ├── Content/
│               ├── ContentStructure/
│               ├── EncodingValidate/
│               ├── FileUpload/
│               ├── InputFormat/
│               ├── InputSecurity/
│               ├── ProtocolValidator/
│               ├── RequestContext/
│               └── RequestSize/
```

## Dependencies

| Package                                     | Version     | Purpose                                 |
| ------------------------------------------- | ----------- | --------------------------------------- |
| `Microsoft.Extensions.Configuration`        | 9.0.0       | Configuration binding                   |
| `Microsoft.Extensions.Configuration.Binder` | 9.0.0       | Options pattern support                 |
| `Microsoft.Extensions.Logging`              | 9.0.0       | Logging infrastructure                  |
| `Polly`                                     | 8.5.0       | Resilience and transient fault handling |
| `Scrutor`                                   | 5.1.0       | Assembly scanning for DI registration   |
| `System.Text.Encodings.Web`                 | 6.0.0       | HTML/URL encoding utilities             |
| `Microsoft.AspNetCore.App`                  | (framework) | ASP.NET Core framework reference        |

## Namespace Reference

| Namespace                                        | Contents                                                             |
| ------------------------------------------------ | -------------------------------------------------------------------- |
| `Sindika.AspNet.Validation`                      | Extension methods (`ServiceCollectionExtensions`)                    |
| `Sindika.AspNet.Validation.Common.Interfaces`    | `IValidator`, `IInputValidator`, `IFieldValidator`, `IFormValidator` |
| `Sindika.AspNet.Validation.Configuration`        | `ValidationSettings`, `InputValidatorsConfiguration`                 |
| `Sindika.AspNet.Validation.ActionFilter`         | `ValidateModelStateFilter`                                           |
| `Sindika.AspNet.Validation.Attributes.General`   | General validation attributes                                        |
| `Sindika.AspNet.Validation.Attributes.String`    | String validation attributes                                         |
| `Sindika.AspNet.Validation.Attributes.Number`    | Number validation attributes                                         |
| `Sindika.AspNet.Validation.Attributes.DateTime`  | DateTime validation attributes                                       |
| `Sindika.AspNet.Validation.Attributes.IpAddress` | IP Address validation attributes                                     |
| `Sindika.AspNet.Validation.Attributes.URL`       | URL validation attributes                                            |
| `Sindika.AspNet.Validation.Attributes.Location`  | Location validation attributes                                       |
| `Sindika.AspNet.Validation.Attributes.Phone`     | Phone validation attributes                                          |
| `Sindika.AspNet.Validation.Binders`              | `DateTimeModelBinder`, `DateTimeModelBinderProvider`                 |
| `Sindika.AspNet.Validation.Formatters`           | `JsonDateTimeInputFormatter`                                         |
| `Sindika.AspNet.Validation.Helper`               | `HttpRequestHelper`, `SecurityRegexHelper`, `ValidationHelper`       |
| `Sindika.AspNet.Validation.Middleware`           | `InputValidationMiddleware`                                          |
| `Sindika.AspNet.Validation.Models`               | Error/response models                                                |
| `Sindika.AspNet.Validation.Input`                | `ContentTypeValidator`, `JsonFormatValidator`                        |
| `Sindika.AspNet.Validation.Field`                | `MandatoryValidator`                                                 |
| `Sindika.AspNet.Validation.Validators`           | Input-Format validators (security, content, protocol, etc.)          |

## Documentation Index

| File                                                                               | Topic                                           |
| ---------------------------------------------------------------------------------- | ----------------------------------------------- |
| [01-overview.md](./01-overview.md)                                                 | This file — library overview and architecture   |
| [02-installation-and-setup.md](./02-installation-and-setup.md)                     | Installation, configuration, and pipeline setup |
| [03-validation-attributes-general.md](./03-validation-attributes-general.md)       | General validation attributes                   |
| [04-validation-attributes-string.md](./04-validation-attributes-string.md)         | String validation attributes                    |
| [05-validation-attributes-number.md](./05-validation-attributes-number.md)         | Number validation attributes                    |
| [06-validation-attributes-datetime.md](./06-validation-attributes-datetime.md)     | DateTime validation attributes                  |
| [07-validation-attributes-ip-address.md](./07-validation-attributes-ip-address.md) | IP Address validation attributes                |
| [08-validation-attributes-url.md](./08-validation-attributes-url.md)               | URL validation attributes                       |
| [09-validation-attributes-location.md](./09-validation-attributes-location.md)     | Location validation attributes                  |
| [10-validation-attributes-phone.md](./10-validation-attributes-phone.md)           | Phone validation attributes                     |
| [11-middleware-and-action-filter.md](./11-middleware-and-action-filter.md)         | Middleware and action filter                    |
| [12-input-validators.md](./12-input-validators.md)                                 | Input and Input-Format validators               |
| [13-models-and-error-responses.md](./13-models-and-error-responses.md)             | Error models and response structures            |
| [14-helpers-binders-formatters.md](./14-helpers-binders-formatters.md)             | Helpers, binders, and formatters                |
| [15-error-codes-reference.md](./15-error-codes-reference.md)                       | Complete error codes reference                  |
| [16-advanced-usage.md](./16-advanced-usage.md)                                     | Advanced usage and integration patterns         |
