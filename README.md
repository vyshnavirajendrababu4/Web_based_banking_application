# s4116079-s4106346-a2

### Author Details
#### 1. Kithmini De Silva - S4116079
#### 2. Vyshnavi Rajendra babu - S4106346


### URL of your GitHub repository: https://github.com/rmit-wdt-s2-2025/s4116079-s4106346-a2.git

# MCBA Banking Web Application — README

**Language:** C# ASP .NET CORE
**IDE:** Visual Studio 2022  
**Database:** SQL Server with EF Core as the ORM
**DB Client Used:** Azure Data Studio

## Steps to setup the project

First, clone the project from the provided URL: https://github.com/rmit-wdt-s2-2025/s4116079-s4106346-a2.git. 
Delete the migration folder inside the ```/s4116079-s4106346-a2/McbaBankingWebApplication/McbaBankingWebApplication``` and recreate it by executing the following commands inside the McbaBankingWebApplication folder: ```/s4116079-s4106346-a2/McbaBankingWebApplication/McbaBankingWebApplication```. 
```
dotnet ef migrations add Init
dotnet ef database update
```

Once the migration scripts are generated, run the application. Ensure all the projects are running. 

To configure the startup projects, follow these steps:

1. Import the project into Visual Studio IDE.
2. Right-click on the project and select "Configure Startup Projects."
3. Choose "Multiple Startup Projects," set the action for main projects to "Start Without Debugging" and then click "Apply" and "OK."

McbaBankingWebApplication: Action: ```Start Without Debugging```   
AdminWebApi: Action: ```Start Without Debugging```  
AdminPortalWebsite: ```Start Without Debugging```  
McbaClassLibrary: ```None```   
McbaClassLibrary.Tests: ```None```   
AdminPortalWebsite.Tests: ```None```  
AdminWebApi.Tests: ```None```   


This setup will allow all projects to run simultaneously.

## URLs
### URL for the Mcba Banking Application: ```https://localhost:7210/```

### Login Credentials
#### User 1 (Matthew Bolger):

```Username: 12345678```
```Password: abc123```

#### User 2 (Rodney Cocker): 

```Username: 38074569```  ```Password: ilovermit2020```

#### User 3 (Shekhar Kalra): 

```Username: 17963428``` 
```Password: youWill_n0tGuess-This!```

### URL for the Admin Protal Website: ```https://localhost:5003/Account/Login```

```Username: admin```
```Password: admin```


## Admin Web API Endpoints

1)Auth – Get JWT token (api/auth)

Method: POST

URL: 
 ```
 https://localhost:7071/api/auth/login
 ```  

Headers: 

Content-Type: application/json

Body (raw -> JSON):
```
{
  "username": "admin",
  "password": "admin"
}
```

Expected 200 Response (example):
```
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJodHRwOi8vc2NoZW1hcy54bWxzb2FwLm9yZy93cy8yMDA1LzA1L2lkZW50aXR5L2NsYWltcy9uYW1lIjoiYWRtaW4iLCJleHAiOjE3NjAyMTM5MjMsImlzcyI6IkFkbWluV2ViQXBpIiwiYXVkIjoiQWRtaW5Qb3J0YWxXZWJzaXRlIn0.LHd3d0jQ5Mt7Ymyj7ueCGYfJkwNsHwgYCziAFfMtEYo"
}
```

2)Get Payees – List all payee details

Method: GET

URL: 
```
https://localhost:7071/api/payees/

```

Headers:

Authorization: Bearer {{jwt}}

Expected 200 Response (example):

```
[
    {
        "payeeID": 1,
        "name": "Optus",
        "address": "2 George St",
        "city": "Sydney",
        "state": "NSW",
        "postcode": "2000",
        "phone": "(02) 9000 0000"
    },
    {
        "payeeID": 2,
        "name": "Optus",
        "address": "1 Lyonpark Rd",
        "city": "Macquarie Park",
        "state": "NSW",
        "postcode": "5678",
        "phone": "(02) 8082 6800"
    },
    {
        "payeeID": 3,
        "name": "Vodafone",
        "address": "177 Pacific Hwy",
        "city": "North Sydney",
        "state": "NSW",
        "postcode": "2060",
        "phone": "(02) 8073 4500"
    }
]
```


No JWT Toeken : 401 Unauthorized

3)Get Payee by Post code

Method: GET

URL: 
```
https://localhost:7071/api/payees/?postcode=2000

```

Headers:

Authorization: Bearer {{jwt}}

Expected 200 Response (example):

```
[
    {
        "payeeID": 1,
        "name": "Optus",
        "address": "2 George St",
        "city": "Sydney",
        "state": "NSW",
        "postcode": "2000",
        "phone": "(02)"
    }
]
```

No JWT Toeken : 401 Unauthorized

4)Update Payees

Method: PUT

URL: 
```
https://localhost:7071/api/payees/1
```

Headers:

Authorization: Bearer {{jwt}}

Content-Type: application/json

Body (raw → JSON):
```
{
  "name": "Optus",
  "address": "2 George St",
  "city": "Sydney",
  "state": "NSW",
  "postcode": "2000",
  "phone": "(02) 9000 0000"
}
```

Expected success: 204 No Content

5)Get All Bill Pays

Method: GET

URL: 
```
https://localhost:7071/api/billpays
```

Headers:

Authorization: Bearer {{jwt}}

Expected 200 Response (example):

[
    {
        "billPayID": 3,
        "accountNumber": 4100,
        "payeeID": 1,
        "amount": 2.0000,
        "scheduleTimeUtc": "2025-10-25T08:48:35.263",
        "period": "OneOff",
        "status": "Pending"
    },
    {
        "billPayID": 1,
        "accountNumber": 4100,
        "payeeID": 2,
        "amount": 2.0000,
        "scheduleTimeUtc": "2025-10-11T08:47:39.348",
        "period": "OneOff",
        "status": "Succeeded"
    }
]

6)Block a Bill Payment

Method: POST

URL: 
```
https://localhost:7071/api/billpays/3/block
```

Headers:

Authorization: Bearer {{jwt}}

Expected success: 204 No Content

7)Unblock BillPayments

Method: POST

URL: 
```
https://localhost:7071/api/billpays/3/unblock
```

Headers:

Authorization: Bearer {{jwt}}

Expected success: 204 No Content
