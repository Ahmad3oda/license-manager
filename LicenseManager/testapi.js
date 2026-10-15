const http = require('http');

const payload = JSON.stringify({ email: 'ahmed@test.com', password: 'Password123!' });

const options = {
  hostname: 'localhost',
  port: 5166,
  path: '/api/auth/login',
  method: 'POST',
  headers: {
    'Content-Type': 'application/json',
    'Content-Length': payload.length
  }
};

const req = http.request(options, res => {
  let data = '';
  res.on('data', chunk => data += chunk);
  res.on('end', () => {
    if (res.statusCode !== 200) {
      console.log('Login failed:', res.statusCode, data);
      return;
    }
    const token = JSON.parse(data).token;
    
    http.get({
      hostname: 'localhost',
      port: 5166,
      path: '/api/users/paged?includeDeleted=true',
      headers: { 'Authorization': `Bearer ${token}` }
    }, res2 => {
      let data2 = '';
      res2.on('data', chunk => data2 += chunk);
      res2.on('end', () => {
        console.log('Paged response:', res2.statusCode);
        console.log(data2);
      });
    });
  });
});

req.write(payload);
req.end();
