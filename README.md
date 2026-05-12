# PDF Processor

Система обработки PDF-документов из двух сервисов: **ApiGateway** и **BackgroundWorker**.

## Стек

| Компонент   | Технология                       |
|-------------|----------------------------------|
| API         | ASP.NET Core 8, Dapper           |
| Worker      | .NET 8 BackgroundService         |
| База данных | PostgreSQL 16                    |
| Очередь     | RabbitMQ 3.13                    |
| Парсинг PDF | PdfPig                           |
| Запуск      | Docker Compose                   |

## Запуск

```bash
docker compose up --build
```

Сервисы поднимаются в правильном порядке автоматически — PostgreSQL и RabbitMQ стартуют первыми, ApiGateway и BackgroundWorker ждут их готовности.

## API

| Метод | URL                     | Описание                                        |
|-------|-------------------------|-------------------------------------------------|
| POST  | /api/pdfs/upload        | Загрузить PDF (multipart/form-data, поле `file`)|
| GET   | /api/pdfs               | Список всех документов                          |
| GET   | /api/pdfs/{id}/text     | Текстовое содержимое документа                  |

## Интерфейсы

- **Swagger UI** → http://localhost:8080/swagger
- **RabbitMQ Management** → http://localhost:15672 (guest / guest)

## Статусы документа

| Статус     | Описание                                          |
|------------|---------------------------------------------------|
| Pending    | Загружен, ожидает обработки                       |
| Processing | Worker взял задачу                                |
| Completed  | Текст извлечён и сохранён                         |
| Failed     | Ошибка обработки (причина в поле `error`)         |

## Просмотр логов

```bash
# Все сервисы
docker compose logs -f

# Конкретный сервис
docker logs pdf_api_gateway -f
docker logs pdf_worker -f
```