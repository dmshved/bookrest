# ADR-003: Use Cursor Pagination

## Status

Accepted

## Date

28.12.2026

## Context

When adding the functionality to retrieve a list of records from the database, I had two options:

- Offset pagination
- Cursor pagination

The most common approach is to use offset pagination - "Pass a page number, pass a page size, let the database skip the rows before the selected page and return the rest."

On the other hand I could use cursor pagination. Instead of jumping to "page 3," the client gets a cursor and asks for "the 
next 20 records after this point."

## Decision

The cursor pagination approach was chosen. The restaurant reservation API involves many scenarios where data changes frequently:

- Client changed profile
- Table reservation state changed
- Client updates the reservation details (for example adds one more guest)

All these changes should be reflected immediately (in real time). Data loss when using offset-based pagination means the loss of important information for anyone who's viewing lists of reservations or customers.

## Rationale

The offset pagination behaves like "Pass a page number, pass a page size, let the database skip the rows before the selected page and return the rest."

This approach works fine for small databases with a few hundred rows.

The cracks show up once the database table grows. At 100k rows, asking for page 10,000 of an admin panel can take half a second or more. At a million rows, it gets worse. The database isn't broken - offset pagination just was never built to skip millions of rows efficiently.

Cursor pagination fixes this, but it changes the behavior of an API. Instead of jumping to "page 3," the client gets a cursor and asks for "the next 20 records after this point."

## Consequences

Easier
- Performance stays consistent no matter how deep the client pages
- No full table count required on every request
- Results stay stable even if new rows are inserted while a user is scrolling

Harder
- Clients can't jump to an arbitrary page, only to the next or previous chunk
- Requires a composite index on the cursor columns to actually pay off
- Slightly more code to maintain, since you now own cursor encoding and decoding