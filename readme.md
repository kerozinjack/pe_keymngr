# University of Pannonia - Project Laboratory 2026/27/1 

This project was developed for the Project Laboratory course. It implements key and room management.

## Installation

### Requirements

- Docker
 - docker compose

### Install and Run

```sh
git clone https://github.com/kerozinjack/pe_keymngr.git
cd pe_keymngr
docker compose up --build
```
The application runs on ports 8080 (HTTP) and 8081 (HTTPS).

## Features

### Role Based Access Control

Users can log in to the application and access features they have access to.

### Roles

#### Administrator

Administrators can manage:
 - rooms
 - equipments for rooms
 - keys for rooms
 - masterkeys for multiple rooms
 - masterkey access for a specific user
 - maintenance windows
 - maintenance tickets

#### Janitor

Janitors can manage:
 - key transaction after identifying themselves using their PIN.
 - maintenance tickets

#### Teacher

Teachers can manage:
 - room reservations with equipment requirements
 - maintenance tickets

#### Operations Director

Operations Directors can access:
 - audit logs which logs everything happening inside the system
 - daily/monthly PDF export of all the reservations, maintenance tickets
 - maintenance tickets

## Technologies used

### Web application

- .Net 10, C#, Blazor
- ef-core
- HTML, CSS, C#

### Database

- SQLite

## ER-diagram

![ER-diagram](images/erdiag.png)

## Container diagram

![container digaram](images/condiag.png)
