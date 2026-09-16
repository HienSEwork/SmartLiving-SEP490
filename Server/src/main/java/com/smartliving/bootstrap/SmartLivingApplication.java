package com.smartliving.bootstrap;

import org.springframework.boot.SpringApplication;
import org.springframework.boot.autoconfigure.SpringBootApplication;

@SpringBootApplication(scanBasePackages = "com.smartliving")
public class SmartLivingApplication {
    public static void main(String[] args) {
        SpringApplication.run(SmartLivingApplication.class, args);
    }
}
